# RavenStudio Avatar Texture Analyzer

Unityでアバターを選ぶと、どのテクスチャがどの衣装や顔のマテリアルで使われているか、解像度を下げた場合にどれくらい容量が変わるかを確認できます。画像、マテリアル、シーン、インポート設定は変更しません。

**0.1.0 プレビュー**　Unity Editor 専用 ・ 日本語 / English ・ 追加パッケージ不要

**[Unity 用パッケージをダウンロード（0.1.0）](https://github.com/Ilisrin/AvatarTextureAnalyzer/raw/refs/heads/main/Downloads/RavenStudio_AvatarTextureAnalyzer_0.1.0.unitypackage)**　[ファイルを確認](Downloads/RavenStudio_AvatarTextureAnalyzer_0.1.0.unitypackage)

[English guide](Documentation~/English.md) · [テスト手順](Documentation~/Testing.md) · [変更履歴](CHANGELOG.md) · [MIT](LICENSE)

## 使い方

1. 配布用の `.unitypackage` を Unity にインポートします。ソースからの場合は `Assets/RavenStudio/AvatarTextureAnalyzer` フォルダーと同名の `.meta` をプロジェクトの `Assets/RavenStudio` にコピーします。両方を入れる必要はありません。
2. Hierarchy でアバターのルートを選択して、上部メニューの **RavenStudio → Avatar Texture Analyzer** を開きます。Prefab も直接指定できます。
3. 対象の名前を確認して **解析** をクリックします。着替え用に無効化した衣装は「非アクティブも含む」で集計できます。
4. **容量順** で大きな画像を探し、行をクリックします。参照先には階層、マテリアルのスロット番号、シェーダーのプロパティ名が表示されます。「画像を探す」で元画像をハイライトします。
5. **試算する長辺上限** を変更し、「削減候補」や「共有のみ」で絞り込みます。対象や設定を変更したら再解析します。

## 数字の見方

例えば、顔と衣装の両方から同じ 4096 × 4096 の RGBA32 画像を参照している場合、ミップなしなら容量は合計 **64 MiB** です。同じ形式で 2048 × 2048 にした場合の推定値は **16 MiB**、削減見込みは **48 MiB** です。実際の設定変更は行いません。

| 表示 | 意味 |
| --- | --- |
| 推定容量 | 読み込まれている Texture2D の各ミップレベルのデータ量を合計。同じオブジェクトは一度だけ計上します。 |
| 共有 | 複数の Renderer または複数の Material が同一のテクスチャを参照しています。同名の別画像は別々に数えます。 |
| 要確認 | 長辺が 2048px を超える、推定 8 MiB 以上、または Read/Write 有効。変更を推奨する一律の基準ではありません。 |
| 削減見込 | 同じ形式で長辺が上限以下になるまで縦横を半分にした場合の差。非 2 累乗の画像は実際のリサイズと異なることがあります。 |
| 対象外 | Cubemap、RenderTexture、Texture2DArray など、Texture2D 以外の参照画像数。 |
| 空の材質枠 | マテリアルが未割り当てのスロット数。未設定のテクスチャプロパティは数えません。 |

検索は画像名、アセットパス、階層、マテリアル名、プロパティ名、画像形式に対応します。上の集計は常に解析対象全体です。CSV のコピーは画面の絞り込みと並び順を反映します。CSV の容量はバイト表記で、推定できない値は空欄です。

## 解析範囲と制約

- 子階層の Renderer が現在参照している sharedMaterials を読みます。非アクティブを除外すると、無効な Renderer も除外します。
- シェーダーが公開するテクスチャプロパティを調べます。描画時に使われない割り当ても含む場合があります。アニメーションによる差し替え、MaterialPropertyBlock、ビルド後の統合結果、VRC メニューの全状態は追跡しません。
- 使用するのは現在の Unity Editor 上の graphicsFormat とミップ数です。GPU の実測常駐量、VRChat のダウンロードサイズ、ビルド後のサイズは分かりません。CPU 側コピー、アライメント、ストリーミングの変動は含みません。算出できない画像は合計から除外します。
- 追加通信や自動保存はありません。表示言語だけを EditorPrefs に保存します。**CSV には素材名とパスが含まれます。** 公開前に内容を確認してください。
- Windows の Unity 2022.3.22f1 で配布ファイルをインポートし、Standard シェーダーのテストデータで解析と参照先の表示を確認しました。Unity 6000.5.10f1 は参照 DLL でのコンパイルのみ確認済みです。実アバターや Poiyomi での動作は未確認です。

## 開発に参加する

[CONTRIBUTING.md](CONTRIBUTING.md) を参照してください。販売アバターや衣装のデータは必要ありません。最小構成での再現手順を歓迎します。
