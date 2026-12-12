# KKS_VR ローカル開発環境・ビルド手順

## 1. 開発環境

対象は Windows 上の Koikatsu Sunshine CharaStudio 用 VR MOD です。ゲーム本体や VR 機器はコンパイルには不要ですが、動作確認には必要です。

[Visual Studio / Build Tools](https://visualstudio.microsoft.com/ja/downloads/) から Visual Studio 2022 または Build Tools 2022 を入手します。Visual Studio Installer で以下を選択してください。

- .NET デスクトップ開発（Build Tools では .NET デスクトップ ビルド ツール）
- MSBuild
- NuGet パッケージ マネージャーまたは NuGet ビルド タスク
- .NET Framework 4.7.2 Targeting Pack
- .NET Framework 4.7.2 SDK

Git は [Git for Windows](https://git-scm.com/download/win) から別途インストールできます。

スタートメニューから Developer Command Prompt for VS 2022 を開き、以下を実行します。通常のコマンドプロンプトでは MSBuild が PATH にない場合があります。

```bat
git --version
msbuild -version
dotnet --list-sdks
```

.NET SDK と .NET Framework Targeting Pack は別物です。SDK が見つからない場合は Installer で .NET SDK の追加を確認してください。プロジェクトは LangVersion=Preview を指定しているため、古いコンパイラで失敗する場合は Visual Studio / SDK を更新してください。

## 2. ソース取得

作業用ディレクトリで実行します。

```bat
git clone https://github.com/monophony-hub/KKS_VR_tune.git
cd KKS_VR_tune
git submodule update --init --recursive
git submodule status --recursive
git rev-parse HEAD
```

VRGIN と VRGIN_OpenXR はサブモジュールです。status の先頭が - の場合は未初期化、+ の場合は親リポジトリが指定するコミットと異なります。ローカル変更がないことを確認してから update を実行してください。

既に clone 済みの場合は、作業内容を保存し、対象ブランチを確認してから git pull --ff-only と git submodule update --init --recursive を実行します。

## 3. NuGet パッケージ復元

リポジトリのルート（KKS_VR.sln がある場所）で実行します。

```bat
msbuild CharaStudioVR\KKS_Studio.csproj /t:Restore /p:Configuration=Release
```

nuget.config に記載された IllusionMods と BepInEx のフィードを利用します。インターネット接続が必要です。ゲーム本体から DLL をコピーする必要はありません。Libs とサブモジュール内の参照 DLL はソース取得時に揃えます。

## 4. コンパイル

```bat
msbuild CharaStudioVR\KKS_Studio.csproj /p:Configuration=Release /m
```

| オプション | 意味 |
| --- | --- |
| /p:Configuration=Release | Release ビルド |
| /m | 並列ビルド |
| /restore | ビルド前にパッケージ復元を実行 |

復元とビルドをまとめる場合：

```bat
msbuild CharaStudioVR\KKS_Studio.csproj /restore /p:Configuration=Release /m
```

VRGIN_OpenXR は ProjectReference により依存プロジェクトとしてビルドされます。KKS_VR.sln 全体や KKS_Game.csproj のビルドは今回の対象外です。

成功時は MSBuild の終了コードが 0 で、次の DLL が生成されます。

```text
bin\KKS\KKS_CharaStudioVR.dll
```

## 5. 配置と動作確認

ゲームと Studio を終了し、既存の DLL を別の場所へバックアップしてから、生成した DLL をゲームのルートから見て以下の場所へ上書きします。

```text
BepInEx\plugins\KKS_VR\KKS_CharaStudioVR.dll
```

これは既存の KKS VR 環境に対する Studio DLL の差し替え手順です。新規導入には README の前提条件と配布パッケージが別途必要です。出力フォルダ内の全 DLL を無条件に上書きしないでください。VRGIN_OpenXR 自体を変更した場合は、その DLL の互換性と配置も別途確認してください。

Studio を --vr 付きで起動し、VR 表示・操作・BepInEx/LogOutput.log のエラーを確認します。問題があれば終了してバックアップを戻します。

## 6. トラブルシューティング

| 症状 | 確認事項 |
| --- | --- |
| msbuild が見つからない | Developer Command Prompt を使用 |
| MSB3644 | .NET Framework 4.7.2 Targeting Pack を追加 |
| MSB4236 | .NET SDK の導入・検出状況を確認 |
| NU1301 / NU1101 | nuget.config、ネット接続、フィードの可用性を確認 |
| 参照 DLL やプロジェクトが見つからない | サブモジュールの取得状態と Libs を確認 |
| 古い DLL が残る | ビルド結果と出力ファイルの更新日時を確認 |

## 7. GitHub Actions

.github/workflows/build.yml は Studio の復元・Release ビルド・DLL の Artifact 保存を実行します。Actions タブで対象コミットの実行結果を確認し、成功した実行の Artifacts から DLL を取得します。これはコンパイル確認であり、VR 実機テストではありません。

NuGet の一部は浮動バージョン指定のため、同じコミットでも将来の復元結果が変わる可能性があります。測定時は使用したコミット SHA と DLL を記録してください。
