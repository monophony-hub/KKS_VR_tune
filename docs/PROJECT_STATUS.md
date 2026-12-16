# KKS_VR 開発状況（PROJECT_STATUS）

更新日：2026-12-16（VRコントローラー入力改善完了・PR #2 マージ）nshine Studio のVR描画性能・画質・操作性を改善する。開発ルールは「KKS_VR 開発プロジェクト指示.txt」を参照する。本書の正本は KKS_VR_tune の docs/PROJECT_STATUS.md とする。資料更新はユーザーの指示に基づく直接コミット、コード変更は原則として作業ブランチとプルリクエストで行い、承認なしにマージしない。本書は進捗の基準とし、実測・報告・仮説を区別する。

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

KKS_VR の CI は windows-2022、再帰サブモジュール取得、MSBuild restore/build（CharaStudioVR/KKS_Studio.csproj、Release）、KKS_CharaStudioVR.dll の artifact 登録。ゲームへの配置処理は無効化。マージ後の実行DLLとコミットの厳密な対応は未確認。12/13の実機性能測定は3.1参照。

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

### 3.1 2026-12-13 性能測定

SteamVR 50%（片眼1488×1556、100%時2576×2696）、72Hz、MultiPass、NIS、FFR OFF、原則キャラ5体。基準MSAA 8、シャドウ VeryHigh / Cascades 4 / Distance 200。SSAO OFF。以下はスクリーンショット安定区間の目視概算であり、厳密なGPUパス別計測ではない。全テストの設定ログ照合は未完了。

| ID | 変更条件 | CPU時間 | GPU時間 | T3比短縮 |
|---|---|---:|---:|---:|
| T3 | renderScale 100% | 6～7ms | 19.5ms | — |
| T4 | renderScale 75% | 6～7ms | 19.3ms | 0.2ms |
| T5 | renderScale 50% | 6～7ms | 18.9ms | 0.6ms |
| T6 | renderScale 25% | 6～7ms | 18.0ms | 1.5ms |
| T9 | MSAA=0（基準 -1、実効8） | 6～7ms | 17.8ms | 1.7ms |
| T8 | シャドウ抑制 | 5～7ms | 14.3ms | 5.2ms |

- T1：upscaling.enabled=true、method=nis、renderScale=25.0、sharpness=0.30、radius=0.95。ログでUnity片眼744×778、OpenVR 026フック、NISリソース生成を確認。画質低下あり。NIS dispatch・出力RTサイズは未確認。GPU時間は未測定。
- T8：OverrideShadows=true、ShadowResolution=Low、ShadowCascades=0、ShadowDistance=0。ログ実値は Low / 1 / 0、MSAA 8、shadows=All。完全OFFではない。3パラメータの個別寄与は未分離。
- T12：同一シーンのキャラクター表示数を変更し、通常シャドウと抑制を比較。共通設定は上記基準を想定（全ログ未照合）。

| 表示体数 | 通常CPU | 通常GPU | 抑制CPU | 抑制GPU | GPU短縮 |
|---:|---:|---:|---:|---:|---:|
| 0 | 3.2ms | 2.7ms | 約3ms | 2.5ms | 0.2ms |
| 1 | 4.0ms | 6.5ms | 約3.5ms | 5.0ms | 1.5ms |
| 3 | 5.5ms | 12.2ms | 約5ms | 9.5ms | 2.7ms |
| 5 | 6.8ms | 18.0ms | 約6ms | 13.7ms | 4.3ms |

T3とT12の5体基準には1.5ms差があるため別系列として扱う。

### 3.2 考察・現在の優先課題

- 5体時CPU時間は概ね5～7msで72Hz予算13.89msを下回り、GPU時間より短い。高負荷時はGPUが主な律速。0体等ではCPU時間がGPU時間を上回る場合もある。
- renderScale 100→25%（画素数75%削減）で1.5ms（7.7%）改善。単純な差分モデルでは解像度依存の正味成分約2ms。純粋なピクセル処理時間ではない。
- MSAA 8→0で1.7ms（8.7%）、シャドウ抑制で5.2ms（26.7%）改善。
- T12の5体18.0msを差分分解すると、抑制時0体2.5ms、シャドウ設定差4.3ms、抑制後のキャラ依存負荷11.2ms。GPU内部の排他的な処理時間ではない。キャラ依存負荷の候補は頂点処理、スキニング、複数パス、補助カメラ、中間RT。未特定。
- 抑制時5体13.7msは72Hz予算に近いが余裕は0.19msのみ。安定性には追加削減が必要。
- 過去のFFR測定では周辺画質の低下を確認したが改善幅は小さいとの報告。今回の比較ではFFRを無効化した。

## 4. テーマ別進捗

### 4.1 FFR / VRS — 動作報告あり、追加調査保留
- OpenVR バージョン選択・診断機能はコミット b61f718 で反映済み。追加 YAML トップレベルキーは openvrDiagnostics（既定 false）、openvrCompositorVersion（既定 0）、openvrSystemVersion（既定 0）。0 は従来選択、非ゼロは厳密なフィルターでフォールバックなし。インターフェース置換・FnTable フックは行わない。
- KKS 設定例は診断 true、Compositor 26、System 0、gameMode left、VRS 有効、fastMode true、preciseResolution false、fastModeUsesHRMCount false、半径 0.40/0.65/0.90、dynamic false、hiddenMask 無効。NIS 有効（70%、sharpness 0.30、radius 0.95、Mip Bias 有効）。12/13の縮小動作確認・性能測定は3.1参照。
- 診断ログは OpenVR 呼び出し、OnSubmit、初期化、NVAPI/VRS 成功等を確認できる。累積カウンターは初回・600回ごと等（箇所によって初回のみ）。EnableVRS 成功は NVAPI の設定受理であり、画質・性能効果の証明ではない。マージ後の実機再検証は未実施。
- 強度の追加調整より、適用範囲と他の律速要因を優先する。
- 同解像度の中間RTにも適用され得るとの公開版の調査結果があるが、現行コード・実際のRTは未確認。
- 必要ならRTの識別子、サイズ、形式、SampleDesc.Count、VRS適用/除外理由、描画回数、GPU時間を調査する。
- シャドウマップ等、視線座標と対応しないRTへ無条件にVRSを適用しない。

### 4.2 Upscaling — 縮小動作確認済み、性能効果は限定的
- T1で縮小とNIS初期化を確認。T3～T6の結果は3.1参照。
- NIS実行回数・出力RT・スキップ理由の直接診断は未実施。
- T7（NIS 100%対OFF）は保留。T13（シャドウ抑制時の縮小）も既存差分から推定可能なため優先度を下げる。抑制5体13.7msを基準に75/50/25%で13.5/13.1/12.2msと推定するが相互作用未検証。

### 4.3 MSAA / メモリ帯域 — 8→0測定済み、帯域律速は未検証
- T9で8→0の比較済み（3.1参照）。必要に応じ4/2およびFFRとの組み合わせを比較する。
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

### 4.6 VRコントローラー入力 — 完了（対象範囲、PR #2 マージ済み）

#### 問題
Windowsの主/副マウスボタン入れ替えをONにすると、VRトリガーによるGUI左クリックが正常に動作しない。物理マウスの設定を維持したままVR側の論理左クリックを実現する。Hand Toolのオブジェクト把持は入れ替えON/OFFとも正常で、修正対象外。

#### 調査
| 操作経路 | 入力処理 | 調査結果 |
|---|---|---|
| Hand Tool・レーザー | GripMenuHandler.CheckInput | WindowsInteropの物理ボタンイベントを送出 |
| Menu Tool・GUI所有中のサムスティック操作 | BetterMenuTool.OnUpdate | カーソル相対移動、トリガー左クリック、スティック押し込み右クリック |
| Menu Tool・GUI所有権解除後のレーザー | VRGIN_OpenXR の MenuHandler.CheckInput | VR.Input.Mouse.LeftButtonDown/Up 等を使用。未補正経路の有力候補（実行経路の直接ログ確認なし） |

#### 解決
- CharaStudioVR/Util/VRMouseInput.cs を追加。GetSystemMetrics(SM_SWAPBUTTON)で設定を取得し、論理ボタンと入れ替え状態から送出する物理ボタンを選択。Down時の物理ボタンを保持してUpに使用し、複数入力の保持数を管理する。
- GripMenuHandler.cs と BetterMenuTool.cs のクリック処理を共通クラスに置換。無効化・レーザー解除等で保持ボタンを解放する。Windows設定、オブジェクト把持、サブモジュールは変更しない。
- [PR #2](https://github.com/monophony-hub/KKS_VR_tune/pull/2)：修正 27df05c、診断 a69a3ff、診断ビルドエラー修正 bb6bd95。診断版の実機ログ取得済み。

#### 実機結果（2026-12-16）
| 操作 | 入れ替えOFF | 入れ替えON |
|---|---|---|
| Hand Tool・レーザー左クリック | OK | OK |
| Menu Tool・サムスティック左クリック | OK | OK |
| Menu Tool・サムスティック右クリック | 未確認 | 未確認 |
| Menu Tool・レーザー左クリック | OK | NG（対応対象外） |
| Hand Tool・オブジェクト把持 | OK | OK |

- LogOutput_1216-1.log：Hand Toolの左クリックOFF 10組、ON 4組のDown/Up補正を確認。
- LogOutput_1216-2.txt：Menu Toolの左クリックOFF/ON各5組、ONの右クリック3組の補正を確認。右クリックのGUI反応は未確認。ログのsent=Trueは送出処理の記録でありOS受理の証明ではない。
- ユーザー判断により、使用頻度の低いMenu Toolのレーザー操作は今回対応しない。既存のサムスティック操作の修正は維持する。Harmony追加・VRGIN_OpenXR変更は不要。
- 最終版：7210619 で一時診断コードを削除し、修正本体を維持。[CI](https://github.com/monophony-hub/KKS_VR_tune/actions/runs/49821608800) 成功を確認。2026-12-16 にユーザーが PR #2 をマージ（マージコミット `bd063fb5263922ef38f779170bb915fa43dc16c9`、GitHub API確認済み）。
- 対象範囲の開発は完了。実機OKは診断版での確認結果であり、診断削除後の最終DLLの実機再確認は未報告。ドラッグ、物理マウスへの副作用、レーザー範囲外でのボタン解放、右クリックの追加実機確認は未完了。

### 4.7 VR GUI表示 — 未解決
- 左右コントローラーにGUIが表示され、通常2つ、場合によって3～4つになるとの報告。
- GUIを1つにすること、重複生成の原因調査、生成・破棄・シーン切替のライフサイクル確認が目標。
- どちらの手に表示するか、切替方法は未決定。

## 5. 次の作業（暫定優先順位）
1. T10：補助カメラの存在・描画回数を確認し、停止前後を比較。AuxiliaryCameraFPS=0は停止ではなく制限なし。
2. T11：DisableAllImageEffects=trueで比較。ログ上有効なBloom/Vignette等の実描画を確認。
3. T14：髪・衣装・アクセサリー等の個別非表示、アニメーション停止による負荷比較。
4. T8追加：シャドウ解像度・カスケード・距離を個別に比較。完全無効化の設定追加も検討。
5. 必要に応じカメラ別描画回数、頂点・メッシュ・マテリアル・SkinnedMeshRenderer数、GPUパス別計測を追加。
6. T7、T13、MSAA 2/4、FFR、ASW/SSW、Hidden Area Maskは必要性に応じ実施。
7. RSF CI整備、入力・GUI改善は独立テーマとして継続可能。

## 6. 測定・変更管理
測定ごとに日時、測定ID、両リポジトリのコミット、実行DLLのバージョン、シーン・キャラクター数、SteamVR設定と実RTサイズ、リフレッシュレート、ASW/SSW、FFR設定、MSAA、Upscaling、GPU/CPU時間、FPS、GPU負荷、メモリコントローラー負荷、画質所見、ログ名を記録する。測定不能項目は未測定とする。架空のシミュレーション値は実測表に混ぜない。

修正時は対象ファイル・関数、目的、差分、ビルド・テスト手順、副作用、結果、コミットIDを記録する。現行ソースを確認してから変更する。

## 7. 更新履歴
- 2026-12-13：初版作成。過去の議論を整理。GitHubの現行コード・原ログ・実機測定との照合は今後実施する。優先順位は提案であり、ユーザーによる確定は未実施。
- 2026-12-13：GitHubへの管理移行。ユーザーが公開リポジトリへの掲載を承認。

- 2026-12-13：両リポジトリの PR #1 マージ確認。KKS_VR CI ビルド成功、VRPerfKit RSF のローカル修正・設定資料反映、LibOVR/include のみでのローカルビルド成功（ユーザー報告）、BUILD.md 更新を記録。性能測定・実機再検証・RSF CI は残課題。

- 2026-12-13：Upscale、MSAA、シャドウ、キャラクター数の性能測定を記録。GPU律速の判断と次回の優先順位を更新。詳細報告書・原ログはユーザー管理のGoogle Driveに保管（公開リポジトリには非公開資料へのリンクを掲載しない）。

- 2026-12-16：4.6にVR入力問題の調査、修正、実機結果、対応対象外と残作業を記録。

- 2026-12-16：VRコントローラー入力改善の最終CI成功、PR #2 マージを確認し、4.6を対象範囲完了に更新。
