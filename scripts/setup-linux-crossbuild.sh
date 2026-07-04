#!/usr/bin/env bash
# Linux 上で DataInsight.App (net8.0-windows / WPF) をクロスビルドするためのセットアップ。
# Ubuntu の dotnet-sdk-8.0 はソースビルド版のため Microsoft.NET.Sdk.WindowsDesktop を含まない。
# Microsoft ビルドの SDK deb から WindowsDesktop SDK ターゲットのみを抽出して補う。
# Windows 上で開発する場合、このスクリプトは不要（通常の .NET 8 SDK でそのままビルド可能）。
set -euo pipefail

SDK_DIR=$(dirname "$(dirname "$(readlink -f "$(command -v dotnet)")")")/sdk
SDK_VER_DIR=$(ls -d "$SDK_DIR"/8.0.* | head -1)

if [ -d "$SDK_VER_DIR/Sdks/Microsoft.NET.Sdk.WindowsDesktop" ]; then
    echo "Microsoft.NET.Sdk.WindowsDesktop は既に存在します: $SDK_VER_DIR"
    exit 0
fi

WORK=$(mktemp -d)
trap 'rm -rf "$WORK"' EXIT
DEB_URL="https://packages.microsoft.com/ubuntu/22.04/prod/pool/main/d/dotnet-sdk-8.0/dotnet-sdk-8.0_8.0.422-1_amd64.deb"

echo "Microsoft ビルド SDK をダウンロード中..."
curl -sSL "$DEB_URL" -o "$WORK/sdk.deb"
dpkg -x "$WORK/sdk.deb" "$WORK/extract"

MS_SDKS=$(ls -d "$WORK"/extract/usr/share/dotnet/sdk/*/Sdks | head -1)
cp -r "$MS_SDKS/Microsoft.NET.Sdk.WindowsDesktop" "$SDK_VER_DIR/Sdks/"
echo "コピー完了: $SDK_VER_DIR/Sdks/Microsoft.NET.Sdk.WindowsDesktop"
