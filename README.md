<p align="center">
  <img src="docs/icon.png" width="128" alt="VFD CPU Meter アイコン" />
</p>

<h1 align="center">VFD CPU Meter</h1>

<p align="center">
  Windows の通知領域（トレイ）に常駐する、VFD（真空蛍光表示管）風の CPU / メモリモニターです。
</p>

<p align="center">
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?logo=windows&logoColor=white" alt="Platform" />
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 10" />
  <img src="https://img.shields.io/badge/UI-WPF-2E8B9A" alt="WPF" />
  <img src="https://img.shields.io/badge/dist-single%20exe-6FE7DC" alt="Single EXE" />
  <img src="https://img.shields.io/badge/font-DotGothic16-7DFFE2" alt="DotGothic16" />
  <img src="https://img.shields.io/badge/license-MIT-green" alt="MIT License" />
</p>

| メーター（通常時） | 設定画面 |
| :---: | :---: |
| <img src="docs/meter.png" width="440" alt="メーター表示" /> | <img src="docs/settings.png" width="360" alt="設定画面" /> |

## 特徴

- **VFD 風の CPU / メモリメーター**: 蛍光表示管をイメージしたグロー付きのデジタル表示。50 分割バーで使用率を表示し、80% を超える区間は赤（レッドゾーン）になります
- **トレイ常駐**: タスクトレイにアイコンを表示し、邪魔にならない半透明ウィンドウとしてデスクトップ右上に表示します
- **ホバー透過**: 通常時はマウスを重ねるとフェードアウトし、背面のウィンドウをそのままクリックできます（クリック透過）。離すと半透明に戻ります
- **固定して自由に配置**: トレイアイコンを左クリックすると固定／解除を切り替え。固定中は不透明になり、ドラッグで移動、端のドラッグでサイズ変更できます
- **設定画面**: 背景色・フォント・太字（BOLD）・文字色・半透明の濃さ・ホバー透過を変更できます。変更は即座に反映され、自動保存されます
- **VFD 風フォントを内蔵**: Google Fonts の `DotGothic16` をアプリに同梱しているので、フォントをインストールしなくても VFD 風の文字で表示できます
- **自己完結の単一 exe**: .NET ランタイムのインストールは不要。`VfdCpuMeter.exe` を置くだけで動きます
- **単一インスタンス**: すでに起動しているときに再度起動すると、新しいウィンドウを増やさず既存の設定画面を開きます

## ダウンロードと起動

1. [Releases](../../releases) から `VfdCpuMeter.exe` をダウンロードする
2. `VfdCpuMeter.exe` を実行する（インストール不要）

ソースからビルドした場合は `publish\VfdCpuMeter.exe` を実行するか、`start.bat` を実行します。

起動すると、プライマリモニターの右上（右端・上端から 16px）に半透明のメーターが表示され、トレイに VFD アイコンが常駐します。初回起動時のみ、操作ヒントのバルーンが表示されます。

> トレイアイコンがオーバーフロー領域（タスクバーの `^`）に隠れている場合は、`^` を開いて操作してください。

## 操作

| 操作 | 動作 |
| --- | --- |
| メーターにマウスを重ねる（通常時） | メーターがフェードアウトし、背面の画面をクリックできるようになる（ホバー透過）。離すと半透明に戻る |
| トレイアイコンを左クリック | 固定／解除を切り替える。固定中は不透明になり、移動・リサイズできる |
| 固定中にドラッグ | ウィンドウを移動する（位置は自動保存） |
| 固定中に端をドラッグ | サイズを変更する（330×220 ～ 1200×900、自動保存） |
| メーター上で右クリック（固定中） | 設定画面を開く |
| トレイアイコンを右クリック | 設定画面を開く |
| アプリをもう一度起動 | 新しいプロセスは起動せず、既存の設定画面を開く |
| 設定画面で `Esc` | 設定画面を閉じる（メーターは常駐を続ける） |

メーター面は CPU / RAM の 2 段表示で、下部には状態（通常時は `LIVE`、固定時は `ADJUST`）だけを表示します。ゲージは 50 分割で、80% を超えた区間（80 の目盛り以降）は赤く表示されます。

## 設定画面

変更は即座にメーターへ反映され、自動的に保存されます。

- **プレビュー**: 固定サンプル（CPU 84.6% / RAM 46.4%）で色・フォント・80% 超の赤表示を確認できます
- **背景色**: 8 色のプリセット（紺・青緑・緑・紫・ワイン・ブラウン・スカイブルー・クリーム）、または「その他の色…」から Windows のカラーダイアログで選択
- **フォント**: 内蔵の `DotGothic16` または PC にインストール済みのフォント。右側の **太字 (BOLD)** チェックで太字表示を切り替え（太字を持たないフォントでは輪郭を重ねて太字を合成します）
- **フォントの色**: 8 色のプリセット、または「その他の色…」から選択
- **半透明の濃さ**: 40% ～ 100%
- **ホバー時に透明化して、下の画面をクリックできるようにする**: ホバー透過の ON / OFF
- **既定値に戻す**: 色・フォント・太字・不透明度・位置とサイズ・ホバー透過を初期状態に戻す（メーターは半透明の通常状態に戻る）
- **アプリを終了**: 設定を保存してメーターとトレイアイコンを終了する
- **閉じる**: 設定画面だけを閉じる（メーターは常駐を続ける）

## 既定値

| 項目 | 既定値 |
| --- | --- |
| 背景色 | `#071A2E` |
| フォントの色 | `#7DFFE2` |
| フォント | `DotGothic16`（アプリに内蔵） |
| フォントの太さ | 標準（`FontBold: false`） |
| 半透明の濃さ | 78%（`0.78`） |
| ウィンドウサイズ | 400 × 296 |
| 初期位置 | 右上（右端・上端から 16px） |
| ホバー透過 | 有効 |

## 設定ファイル

設定は `%APPDATA%\VfdCpuMeter\settings.json` に保存されます。手動で編集しても構いません（壊れた値は読み込み時に既定値へ補正されます）。

```json
{
  "BackgroundColor": "#071A2E",
  "BackgroundOpacity": 0.78,
  "FontFamily": "DotGothic16",
  "FontBold": false,
  "FontSize": 12,
  "FontColor": "#7DFFE2",
  "WindowLeft": 1024,
  "WindowTop": 16,
  "WindowWidth": 400,
  "WindowHeight": 296,
  "HoverPassThrough": true
}
```

- `WindowLeft` / `WindowTop` は画面位置です（環境によって値は変わります）
- 予期しないエラーは `%APPDATA%\VfdCpuMeter\error.log` に記録されます

## 動作環境

- Windows 10 / 11（x64）
- 追加のランタイムインストール不要（self-contained 単一 exe）
- 配布 exe は約 70MB（圧縮済み）。初回起動時にネイティブライブラリが `%TEMP%\.net\` へ展開されます

## ビルド

.NET 10 SDK が必要です。

```bat
build.bat
```

`build.bat` は Release 構成で自己完結の単一 exe を `publish\VfdCpuMeter.exe` に出力します（`publish\Assets\Fonts\OFL.txt` も同梱されます）。

手動で実行する場合:

```powershell
dotnet publish .\VfdCpuMeter.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o .\publish
```

- 対象フレームワーク: `net10.0-windows`（WPF + Windows Forms の `NotifyIcon` を併用）

## プロジェクト構成

```text
.
├─ VfdCpuMeter.csproj              プロジェクト定義（net10.0-windows / WPF + WinForms）
├─ app.manifest                    高 DPI 対応など
├─ App.xaml / App.xaml.cs          単一インスタンス、トレイ、タイマー、設定保存、終了処理
├─ MainWindow.xaml(.cs)            メーターウィンドウ（ホバー透過、固定、移動、リサイズ）
├─ SettingsWindow.xaml(.cs)        設定画面（プレビュー、色・フォント・太字・不透明度・リセット・終了）
├─ Controls/
│  ├─ MeterControl.cs              背景／ぼかしグロー／クリスプ前景の 3 レイヤー描画
│  └─ FontPreviewControl.cs        設定画面のフォント見本（合成太字に対応）
├─ Rendering/MeterPainter.cs       VFD 風レイアウト、50 分割バー、80% 超の赤ゾーン、目盛り
├─ Models/                         AppSettings、MeterSnapshot、MeterAppearance、FontChoice
├─ Services/                       設定保存、CPU/RAM 計測、Win32 相互運用、フォント、トレイ、色ユーティリティ
├─ Assets/
│  ├─ Fonts/DotGothic16-Regular.ttf  内蔵フォント
│  ├─ Fonts/OFL.txt                フォントライセンス
│  ├─ vfd.ico                      アプリアイコン（16〜256px のマルチサイズ）
│  └─ vfd-preview.png              アイコンのプレビュー画像
├─ docs/                           README 用スクリーンショット
├─ tools/make_icon.py              アイコン生成スクリプト（開発用）
├─ build.bat                       ビルド＋publish 用スクリプト
├─ start.bat                       publish 済み exe の起動用スクリプト
├─ .gitignore
├─ LICENSE                         MIT License
└─ README.md
```

## 仕組みメモ

- CPU 使用率は `GetSystemTimes`、メモリ使用量は `GlobalMemoryStatusEx` から 1 秒間隔で取得しています
- 描画は WPF のハードウェアアクセラレーションを利用します。リモートデスクトップなどではソフトウェア描画になる場合があります
- ホバー透過は `WS_EX_TRANSPARENT` の付け外しとカーソル位置のポーリング、ウィンドウの不透明度アニメーションで実現しています
- 常駐アプリのため、終了するときは設定画面の「アプリを終了」を使ってください

## ライセンス

このリポジトリのソースコードおよび配布する実行ファイル（`VfdCpuMeter.exe`）は [MIT License](LICENSE) の下で公開しています。

同梱しているフォント `DotGothic16` は MIT License の対象ではなく、SIL Open Font License 1.1 に従います（下記「フォントライセンス」参照）。

## フォントライセンス

`DotGothic16` は Google Fonts で配布されている SIL Open Font License 1.1 のフォントです。

- https://fonts.google.com/specimen/DotGothic16
- ライセンス全文: [`Assets/Fonts/OFL.txt`](Assets/Fonts/OFL.txt)（ビルド成果物の `publish/Assets/Fonts/OFL.txt` にも同梱されます）
