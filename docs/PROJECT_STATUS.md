# KKS_VR 開発状況（PROJECT_STATUS）

更新日：2026-12-17（GUI改善完了・PR #3 マージ、VR操作リファレンス追加）

## 1. 目的・管理方針
Koikatsu Sunshine Studio のVR描画性能・画質・操作性を改善する。開発ルールは「KKS_VR 開発プロジェクト指示.txt」を参照する。本書の正本は KKS_VR_tune の docs/PROJECT_STATUS.md とする。資料更新はユーザーの指示に基づく直接コミット、コード変更は原則として作業ブランチとプルリクエストで行い、承認なしにマージしない。本書は進捗の基準とし、実測・報告・仮説を区別する。

## 2. 開発対象と環境
- KKS_VR: https://github.com/monophony-hub/KKS_VR_tune
- VRPerfKit RSF: https://github.com/monophony-hub/VRPerfKit_RSF_KKS
- 上記はユーザーが作成したフォーク。ChatGPTから両リポジトリの参照に成功。デフォルトブランチは master、公開設定は Public、取得した権限情報では push=true。両リポジトリの PR #1 は master にマージ済み（GitHub API で確認）。確認時点の master HEAD は下記 2.1 を参照。
- Windows 11 / RTX 5060 (8GB) / 12コアCPU / Quest 2 / Air Link / Virtual Desktop（所有済み） / SteamVR・OpenVR / D3D11。
- 基準リフレッシュレート72Hz（ネイティブ描画予算13.89ms）。安定した補間描画も選択肢とする。

#
- 2026-12-17：PR #3 マージ、GUI改善の総合実機テスト（16 OK、3未確認）、Quest 2操作リファレンスを記録。過去更新で欠損した冒頭を旧版から復元。
