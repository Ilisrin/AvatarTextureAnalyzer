# Contributing

不具合には Unity のバージョン、対象プラットフォーム、再現手順、期待値と結果を添えてください。実際の素材を使わず、標準シェーダーと単色画像で再現できる例が理想です。

変更時は [テスト手順](Documentation~/Testing.md) を実施し、未確認の項目も明記してください。画像やマテリアルを書き換える機能、解析結果の自動送信、外部 SDK の必須化は対象外です。

Python 3.9 以降でリポジトリ直下から `python Tools/package.py` を実行すると、明示した配布対象だけを含む Unity パッケージを `dist` に生成し、アーカイブの内容を照合します。

Please provide minimal reproduction steps, Unity version, build target and expected versus actual results. Use synthetic data. Do not upload commercial assets, private project paths, unsanitized CSV files or account details. Keep the scanner read-only.
