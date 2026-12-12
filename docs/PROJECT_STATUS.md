# KKS_VR 開発状況（PROJECT_STATUS）

更新日：2026-12-13（ビルド環境整備・ローカル修正反映完了）

## 1. 目的・管理方針
Koikatsu Sunshine Studio のVR描画性能・画質・操作性を改善する。開発ルールは「KKS_VR 開発プロジェクト指示.txt」を参照する。本書の正本は KKS_VR_tune の docs/PROJECT_STATUS.md とする。資料更新はユーザーの指示に基づく直接コミット、コード変更は原則として作業ブランチとプルリクエストで行い、承認なしにマージしない。本書は進捗の基準とし、実測・報告・仮説を区別する。

## 2. 開発対象と環境
- KKS_VR: https://github.com/monophony-hub/KKS_VR_tune
- VRPerfKit RSF: https://github.com/monophony-hub/VRPerfKit_RSF_KKS
- 上記はユーザーが作成したフォーク。ChatGPTから両リポジトリの参照に成功。デフォルトブランチは master、公開設定は Public、取得した権限情報では push=true。両リポジトリの PR #1 は master にマージ済み（GitHub API で確認）。確認時点の master HEAD は下記 2.1 を参照。
- Windows 11 / RTX 5060 (8GB) / 12コアCPU / Quest 2 / Air Link / Virtual Desktop（所有済み） / SteamVR・OpenVR / D3D11。
- 基準リフレッシュレート72Hz（ネイティブ描画予算13.89ms）。安定した補間描画も選択肢とする。

### 2.1 開発環境整備・ソース反映状況

| 対象 | 状況 | 参照 |
|---|---|---|
| KKS_VR | VS2022/MSBuild による Studio 用 DLL の CI ビルド成功、成果物確認済み。PR #1 マージ済み | [PR #1](https://github.com/monophony-hub/KKS_VR_tune/pull/1)、[CI run](https://github.com/monophony-hub/KKS_VR_tune/actions/runs/49032466885)、[BUILD.md](https://github.com/monophony-hub/KKS_VR_tune/blob/master/docs/BUILD.md) |
| VRPerfKit RSF | RDM シェーダー生成修正、KKS 向け OpenVR/VRS 診断ソース、設定仕様・導入手順・YAML を反映。PR #1 マージ済み | [PR #1](https://github.com/monophony-hub/VRPerfKit_RSF_KKS/pull/1) |
| VRPerfKit RSF ローカルビルド | ユーザーがマージ後の Windows ビルド成功を報告。LibOVR/include のみでも成功 | [BUILD.md](https://github.com/monophony-hub/VRPerfKit_RSF_KKS/blob/master/docs_kks/BUILD.md) |
| VRPerfKit RSF CI | 未着手（導入作業は保留）。Oculus SDK の取得・利用条件、再現可能な依存バージョンを検討する | — |

確認時点の master HEAD：
- KKS_VR_tune: `1217a449c08406aac065e47d2420d117085b53a3`
- VRPerfKit_RSF_KKS: `954094b6545dcc3e4043d4a4cd6b9f07c100fc1e`（BUILD.md 更新。PR #1 マージコミットは `a706ed506c37df86474ee9231b025340f013c547`）

KKS_VR の CI は windows-2022、再帰サブモジュール取得、MSBuild restore/build（CharaStudioVR/KKS_Studio.csproj、Release）、KKS_CharaStudioVR.dll の artifact 登録。ゲームへの配置処理は無効化。マージ後の再ビルド・実機確認は未確認。

VRPerfKit RSF のローカルビルドは VS2022 x64、CMake、Windows SDK/FXC、再帰サブモジュール、NVIDIA 公式 NVAPI、Oculus PC SDK の LibOVR/include が必要。OVR_CAPI.h 単体では不足し、OVR_CAPI_D3D.h 等の関連ヘッダーも必要。LibOVR の静的ライブラリはリンクしない。SDK バージョン、NVAPI SHA、クリーンビルド条件は未確認。RDM シェーダー生成不足は解決済み。

VRPerfKit RSF の主な反映コミット：
- `658c18a`：RDM シェーダーヘッダー生成設定修正。
- `4bdf167`：docs_kks/CONFIGURATION.md。
- `a6a36ac`：docs_kks/KKS_SETUP.md。
- `13848ce`：docs_kks/vrperfkit_RSF.yml。
- `b61f718`：OpenVR/VRS 診断ソース5ファイル。ユーザー提供ソースと Git blob SHA 一致確認済み。YAML も一致確認済み。
- `954094b`：BUILD.md をビルド成功・include のみの構成に更新。

KKS 向け資料：[設定仕様](https://github.com/monophony-hub/VRPerfKit_RSF_KKS/blob/master/docs_kks/CONFIGURATION.md)、[導入手順](https://github.com/monophony-hub/VRPerfKit_RSF_KKS/blob/master/docs_kks/KKS_SETUP.md)、[設定例](https://github.com/monophony-hub/VRPerfKit_RSF_KKS/blob/master/docs_kks/vrperfkit_RSF.yml)。一時的な README-KKS-diagnostics.txt は登録せず、内容を仕様書へ整理した。今後のソース共有は個別ファイル添付を推奨（ZIP から GitHub への直接転送に制約があった）。

## 3. 現状と測定情報
以下は過去の会話・ユーザー報告に基づく。原測定ログとの照合は未実施。ソース反映状況は 2.1 のとおり。

| 項目 | 状況 |
|---|---|
| SteamVR解像度 | 自動100%で片目2576×2696との報告。別測定で50%・1448×1556、約20ms。設定・基準解像度の差があるため直接比較不可 |
| GPU負荷 | タスクマネージャー3D 50～70%程度。CPUも突出したコア負荷なしとの報告。律速箇所は未確定 |
| FFR | 動作・性能改善の報告あり。理論シェーディング量を約30%まで下げても画質差は周辺の軽いギザギザ程度とのユーザー報告 |
| FFR改善幅 | 過去の議論では約0.6～1.7ms以上の例が言及されたが、原測定条件未照合。確定ベンチマークとして扱わない |
| MSAA | 通常8×との過去の議論。設定変更機能ありとの報告。0でギザギザが目立ったというユーザーの記憶あり。独立した比較は未確認 |
| Upscaling | NIS・Render Scale 70%・Sharpness 0.3・Mip Bias有効との過去のログ要約。画質・処理時間に明確な変化なしとのユーザー報告。実行経路未確認 |

## 4. テーマ別進捗

### 4.1 FFR / VRS — 動作報告あり、追加調査保留
- OpenVR バージョン選択・診断機能はコミット b61f718 で反映済み。追加 YAML トップレベルキーは openvrDiagnostics（既定 false）、openvrCompositorVersion（既定 0）、openvrSystemVersion（既定 0）。0 は従来選択、非ゼロは厳密なフィルターでフォールバックなし。インターフェース置換・FnTable フックは行わない。
- KKS 設定例は診断 true、Compositor 26、System 0、gameMode left、VRS 有効、fastMode true、preciseResolution false、fastModeUsesHRMCount false、半径 0.40/0.65/0.90、dynamic false、hiddenMask 無効。NIS 有効（70%、sharpness 0.30、radius 0.95、Mip Bias 有効）だが効果未確認。
- 診断ログは OpenVR 呼び出し、OnSubmit、初期化、NVAPI/VRS 成功等を確認できる。累積カウンターは初回・600回ごと等（箇所によって初回のみ）。EnableVRS 成功は NVAPI の設定受理であり、画質・性能効果の証明ではない。マージ後の実機再検証は未実施。
- 強度の追加調整より、適用範囲と他の律速要因を優先する。
- 同解像度の中間RTにも適用され得るとの公開版の調査結果があるが、現行コード・実際のRTは未確認。
- 必要ならRTの識別子、サイズ、形式、SampleDesc.Count、VRS適用/除外理由、描画回数、GPU時間を調査する。
- シャドウマップ等、視線座標と対応しないRTへ無条件にVRSを適用しない。

### 4.2 Upscaling — 最優先の未解決課題
- 仮説：IVRSystem::GetRecommendedRenderTargetSize のフック未実行、初期化順序、Unity側の解像度上書き、Submit経路でのスキップ、テクスチャ形式/MSAAの制約、または拡大コストによる相殺。
- 最初に現行RSFコードの解像度取得・Submit・NIS処理を確認する。
- コード変更前に SteamVR 100%/RSF OFF、SteamVR 50%/RSF OFF、SteamVR 100%/RSF 50% を比較する。実際の画素数を確認し、必要ならRSF 25%も試す。FFR OFF、MSAA・シーン固定、再起動して測定。
- 診断候補：元の推奨解像度、変更後の推奨解像度、Unity実描画RT、Submit入力/出力（左右・配列・bounds・サンプル数）、実行/スキップ回数と理由、GPU時間。
- RSF単独修正をまず検討。Unityが縮小値を採用しない場合はKKS_VR側の解像度制御も検討する。二重縮小を避ける。

### 4.3 MSAA / メモリ帯域 — 未検証
- MSAA 8/4/2/0 × FFR ON/OFF を同条件で比較する。
- MSAAはサンプル単位のカバレッジ・深度・カラー保存等に影響。VRSは主にシェーディング頻度を削減。両者の性能効果は単純加算できない。
- GPU-Z等でMemory Controller Load、GPUクロック、VRAM使用量を記録。可能ならGPUプロファイラーを利用する。
- メモリ帯域・ROP律速は仮説であり、GPU使用率だけでは判定できない。

### 4.4 ASW / SSW — 比較未実施
- Quest 2の72Hzで36fps、90Hzで45fpsの補間運用を候補とする。
- Air Link ASWとVirtual Desktop SSWを比較。実描画解像度を揃え、補間の有無、GPU時間、安定性、髪・手・GUIのアーティファクトを確認。
- 左右交互レンダリング（AER）は研究候補だが、既存補間方式を優先する。

### 4.5 Hidden Area Mask / その他 — 未検証
- マスクの実際の適用範囲と効果を確認。レンズで見えない領域の描画削減を検討。
- Single Pass Instanced、不要なミラー描画、影の再利用、LOD、動的解像度等は将来候補。互換性・効果未確認。

### 4.6 VRコントローラー入力 — 未解決
- Windowsの主/副マウスボタン入れ替えをONにしているとVRトリガーのクリックにも影響するとの報告。
- 物理マウスの設定は維持し、VRトリガーでは通常の左クリック相当を実現する。
- KKS_VRの入力変換・イベント送出経路を確認してから修正する。

### 4.7 VR GUI表示 — 未解決
- 左右コントローラーにGUIが表示され、通常2つ、場合によって3～4つになるとの報告。
- GUIを1つにすること、重複生成の原因調査、生成・破棄・シーン切替のライフサイクル確認が目標。
- どちらの手に表示するか、切替方法は未決定。

## 5. 次の作業（暫定優先順位）
1. 開発環境整備・ローカル修正反映は完了。次回は必要に応じて VRPerfKit RSF の CI 整備（Oculus SDK の取得・利用条件、NVAPI/SDK バージョン固定、ビルド成果物）を検討する。性能改善の優先課題は引き続き Upscaling。
2. Upscalingのソース調査と設定比較。既存の OpenVR/VRS 診断ログを活用し、不足する場合は最小限の追加診断を行う。
3. MSAA・FFRの組み合わせ測定とメモリコントローラー負荷の記録。
4. ASW/SSW比較。
5. Hidden Area Mask、VRS適用範囲の追加調査（必要性に応じて）。
6. 入力・GUI改善は独立テーマとして並行可能。

## 6. 測定・変更管理
測定ごとに日時、測定ID、両リポジトリのコミット、実行DLLのバージョン、シーン・キャラクター数、SteamVR設定と実RTサイズ、リフレッシュレート、ASW/SSW、FFR設定、MSAA、Upscaling、GPU/CPU時間、FPS、GPU負荷、メモリコントローラー負荷、画質所見、ログ名を記録する。測定不能項目は未測定とする。架空のシミュレーション値は実測表に混ぜない。

修正時は対象ファイル・関数、目的、差分、ビルド・テスト手順、副作用、結果、コミットIDを記録する。現行ソースを確認してから変更する。

## 7. 更新履歴
- 2026-12-13：初版作成。過去の議論を整理。GitHubの現行コード・原ログ・実機測定との照合は今後実施する。優先順位は提案であり、ユーザーによる確定は未実施。
- 2026-12-13：GitHubへの管理移行。ユーザーが公開リポジトリへの掲載を承認。

- 2026-12-13：両リポジトリの PR #1 マージ確認。KKS_VR CI ビルド成功、VRPerfKit RSF のローカル修正・設定資料反映、LibOVR/include のみでのローカルビルド成功（ユーザー報告）、BUILD.md 更新を記録。性能測定・実機再検証・RSF CI は残課題。
