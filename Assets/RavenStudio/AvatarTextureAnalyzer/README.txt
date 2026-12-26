RavenStudio Avatar Texture Analyzer   0.1.0   /   Preview

1. Hierarchy で対象アバターのルートを選びます。
2. Unity 上部の RavenStudio → Avatar Texture Analyzer を開きます。
3. 対象を確認して「解析」。各行を押すと参照元が表示されます。
4. 長辺上限は試算専用です。変更後は「再解析」を押します。

同じ Texture2D は1枚として計上します。全ミップの推定値であり、
実測 VRAM、CPU コピー、配布サイズ、ビルド後のデータ量は含みません。
CSV にはパスや素材名が含まれます。公開前に確認してください。
アバター、インポート設定、マテリアルは変更しません。

Select the root, open RavenStudio → Avatar Texture Analyzer and click Scan.
Click a row for references. Cap values simulate changes only.
The footprint excludes CPU copies, build-time changes and residency effects.
CSV contains asset paths. Do not share it without reviewing it.

Remove Assets/RavenStudio/AvatarTextureAnalyzer to uninstall.
See LICENSE.txt for the MIT license.
