# テストと再現手順

## 0.1.0 の確認範囲

| 検査 | 結果 |
| --- | --- |
| Unity 2022.3.22f1 / 6000.5.10f1 参照 DLL でのコンパイル | 本体・テストともに成功 |
| Unity 非依存の C# ロジック | 29 項目成功。付属の Roslyn と .NET 6 ランタイムを使用 |
| 模擬オブジェクトを使った走査 | 12 項目成功。Unity 本体の代わりにテスト用の型を使用 |
| Windows・Unity 2022.3.22f1・Direct3D 11 | EditorSmoke が成功。共有画像の重複排除、容量、非アクティブな子の除外、元の参照の保持を確認 |
| 0.1.0 の配布パッケージ | 別の空のプロジェクトにインポートし、解析画面で画像 3 件、共有 1 件、合計 25.46 MiB を確認 |
| Unity 6 での実行、実アバター、Poiyomi | 未確認 |
| GitHub Actions | [実行履歴](https://github.com/Ilisrin/AvatarTextureAnalyzer/actions)でコミットごとの結果を確認できます。 |

配布テストでは Standard シェーダーの Sleeve と Coat に同じ 2048 × 2048 の RGBA32 画像（全ミップあり）を割り当てました。画像の行を展開すると双方の `_MainTex` が表示され、推定 21.33 MiB は合計に一度だけ加算されました。残りはミップなしの RGBA32 画像 2 枚（1024 × 1024、256 × 128）です。

配布ファイルの SHA-256 は `cc1333c8af65a5b49ebb78d6bd9109676733d916a719caea50e9fcaeb139fb34` です。

## ロジック

.NET 8 SDK がある環境でリポジトリ直下から実行します。

```sh
dotnet run --project "Tests~/CoreTests.csproj" --configuration Release
dotnet run --project "Tests~/Fixtures/ScannerTests.csproj" --configuration Release
```

RGBA32、ブロック圧縮のモデル、縦長、非 2 累乗、ミップの端数、未知の形式、オーバーフロー、同名の別画像、共有、検索、CSV の引用処理を検査します。テストでは各ミップの計算関数を差し替えています。Unity 自身の API の動作は次のテストで確認します。

2 番目のテストでは非アクティブな子階層、同名テクスチャ、欠落したシェーダー、空スロットを模擬します。`Fixtures` は Unity プロジェクトに入れないでください。

## Unity での最小テスト

1. 空の Built-in Render Pipeline プロジェクトにツールを入れ、コンパイルエラーがないことを確認します。
2. ソース ZIP の `Tests~/EditorSmoke.cs` を、テスト用プロジェクトの `Assets/RavenStudio/AvatarTextureAnalyzer/Editor` 内にコピーします。
3. **RavenStudio → Tests → Texture Analyzer Smoke Test** を実行します。Console に「Avatar Texture Analyzer smoke test passed.」が表示されることを確認します。
4. このテストは一時オブジェクトを生成して破棄します。非アクティブの除外、共有、容量、元の参照の保持を検査します。配布ファイルにはテストコードを含めません。

## 画面の手動テスト

- ルートを未指定のとき解析は無効。Renderer のないルートを解析すると案内が表示される。
- 同じ画像を異なるマテリアルに設定し、画像は1件、参照先は複数になることを確認する。
- 画像行を展開して参照先を確認し、検索、共有のみ、長辺上限、CSV、日本語と英語の切り替えを確認する。
- 同一ファイル名の別画像を用意し、共有扱いされないことを確認する。
- 解析前後でシーン、Prefab、Material、TextureImporter の差分が増えないことを確認する。
