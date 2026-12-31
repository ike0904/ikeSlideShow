<div style="page-break-after: always; text-align: center; padding-top: 55mm;">
<p style="font-size: 26pt; font-weight: bold; color: #1a1a2e; margin: 0 0 6px;">ikeSlideShow</p>
<p style="font-size: 14pt; color: #555; margin: 0 0 24px;">イケスライドショー</p>
<p style="font-size: 13pt; color: #333; margin: 0 0 16px;">ユーザーマニュアル / User Manual</p>
<p style="font-size: 11pt; color: #888; margin: 0 0 50px;">v0.4.0</p>
<hr style="width: 50%; border: none; border-top: 1px solid #ccc; margin: 0 auto 24px;">
<p style="font-size: 9.5pt; color: #666; margin: 0 0 6px;">日本語マニュアルは次のページから始まります。</p>
<p style="font-size: 9.5pt; color: #666; margin: 0;">English manual starts on the second half of this document.</p>
</div>

# ikeSlideShow ユーザーマニュアル

(対象バージョン: v0.4.0)

## 1. 特徴

フォルダの中の写真・動画を、全画面のスライドショーで再生する Windows アプリです。

* **ゆっくり動くスライドショー**: 写真ごとにズームと移動の向きを変えて、ゆっくり動かします（Ken Burns 効果）。写真の切り替えはクロスフェードです。
* **縦長の写真・縦動画もきれいに**: 切り抜かずに全体を表示し、背景にぼかした画像を敷きます。
* **スマホの写真・動画に対応**: iPhone の HEIC、縦動画・逆さま動画の向きも正しく表示します。
* **横倒しの写真を自動で直す**: 顔の向き・文字の向きから、横倒しの写真を見つけて正しい向きにします。試験的に AI モデルでの判定も使えます。
* **2 画面にも対応**: テレビなど、再生するモニターを選べます。
* **日本語 / 英語**: 設定画面の右上のボタンで、表示の言語を切り替えられます。
* **インストール不要**: exe をダブルクリックするだけで起動します。

<div style="page-break-before: always;"></div>

## 2. 動作環境・起動方法

### 必須環境

| 項目 | 内容 |
| :------------ | :------------------------------------------------ |
| **OS** | Windows 10（バージョン 2004 以降）/ Windows 11（64bit） |
| **ランタイム** | .NET 10 デスクトップ ランタイム（入っていない場合は、初回起動時に案内が出ます） |

### 対応ファイル

| 種類 | 拡張子 |
| :-------- | :---------------------------------------------------- |
| 写真 | jpg / jpeg / jfif / heic / heif / avif / png / webp / dng / gif / bmp / tif / tiff |
| 動画 | mp4 / mov / m4v / 3gp / 3g2 / wmv / avi / mkv / webm / mts / m2ts |

HEIC・AVIF・DNG や、iPhone の動画（HEVC）を再生するには、Microsoft Store の拡張機能（「HEIF 画像拡張機能」「HEVC ビデオ拡張機能」「AV1 Video Extension」「Raw Image Extension」など）が必要です。読めないファイルは飛ばして次へ進みます。

### 起動方法

インストール作業は不要です。

1. 配布された zip を展開し、**`ikeSlideShow.exe`** を任意のフォルダに置きます。
2. **ダブルクリックで起動**します。設定画面が開きます。

<div style="page-break-before: always;"></div>

## 3. 設定画面

<img src="pic/settings.png" style="width: 54mm;">

| 項目 | 説明 |
| :---------------------- | :------------------------------------------------ |
| **English / 日本語** | 表示の言語を切り替えます（右上のボタン）。初めて起動したときは Windows の表示言語に合わせます |
| **写真・動画のフォルダ** | 再生するフォルダ。「参照...」で選ぶか、フォルダを画面にドラッグ＆ドロップします（ファイルを落とすと、そのファイルのあるフォルダになります） |
| **サブフォルダも含める** | フォルダの中のフォルダの写真・動画も再生します |
| **表示秒数** | 写真 1 枚を表示する秒数（2〜60 秒） |
| **動きの強さ** | ズーム・移動の大きさ（0 で動きなし〜10） |
| **順番** | 名前順 / シャッフル。名前順は、そのフォルダの写真・動画を先に、そのあとサブフォルダを 1 つずつ名前順に並べます（名前の並びはエクスプローラーと同じです） |
| **動画の長さ** | 最後まで / 表示秒数だけ。表示秒数より短い動画は、最後のコマで止めて表示秒数まで表示します |
| **動画の音を再生** | 動画の音を再生します |
| **繰り返し** | 最後まで再生したら最初に戻ります |
| **再生するモニター** | 設定画面と同じモニター / ディスプレイ 1, 2 ... から選びます。モニターが 1 台のときは選べません（薄く表示されます） |
| **自動回転** | 横倒しの写真を自動で正しい向きにします（「5. 自動回転について」を参照） |
| **AIモデルでも判定（試験的）** | 自動回転に AI モデルも使います。初めてオンにしたときに確認が出て、「はい」を選ぶと約 80MB のモデルをダウンロードします（「いいえ」ならオフのままです）。自動回転がオフのときは選べません |

表示秒数・動きの強さは、数字を入力するほか、欄を上下にドラッグするか、マウスのホイールでも変えられます（表示秒数は Shift キーを押しながらだと 5 秒ずつ）。

設定は自動で保存され、次回の起動時に使われます。

<div style="page-break-before: always;"></div>

## 4. 基本的な使い方

### ステップ 1: フォルダを選ぶ

「参照...」を押すか、エクスプローラーからフォルダを設定画面にドラッグ＆ドロップします。見つかった写真・動画の数が下に表示されます。

### ステップ 2: スライドショーを始める

「スライドショー開始」ボタンを押すか、**Enter キー** を押します。全画面で再生が始まります。

### ステップ 3: 再生中の操作

| キー | 動作 |
| :---------- | :-------------------------------------------------- |
| **スペース** | 一時停止 / 再開 |
| **← / →** | 前の写真 / 次の写真 |
| **Esc** | 終了して設定画面に戻る |

再生中はパソコンがスリープしません。

再生中にフォルダへ写真・動画を追加すると、次の周（最後まで再生して最初に戻ったとき）から再生されます。

<div style="page-break-before: always;"></div>

## 5. 自動回転について

写真の向きは、まずカメラが記録した向きの情報（EXIF）で直します。そのうえで「自動回転」がオンのときは、次の順に横倒しの写真を探して直します。

1. **顔の向き**: 写っている顔がまっすぐになる向きに回します。
2. **文字の向き**: 顔が無い写真は、文字（手紙・メモ・スクリーンショットなど）が横書きで読める向きに回します。横倒しだけを直し、逆さま・文字が少ない写真・縦書きは回しません。日本語の文字認識が入った Windows が必要です。
3. **AI モデル（試験的・オプション）**: 顔でも文字でも判定できない写真（絵や物の写真など）の横倒しを判定します。写真を 4 方向に回して判定し、4 回とも同じ答えのときだけ回します。逆さまは判定しません。また、顔の向きで回そうとした写真でも、AI が「正しい向き」と判定したら回しません（写真に写った絵やお札の顔に反応して回してしまうのを防ぎます）。

動画は、ファイルに記録された回転の情報を読んで、常に正しい向きで表示します（設定は不要です）。

### 注意

* 自動回転は、元のファイルを書き換えません。表示するときだけ回します。
* 花火や真上から撮った物など、向きがはっきりしない写真を回してしまうことがあります。気になる場合は AI モデルのオプションをオフにしてください。
* AI モデルは、[DuarteBarbosa/deep-image-orientation-detection](https://huggingface.co/DuarteBarbosa/deep-image-orientation-detection)（MIT ライセンス）を使っています。

<div style="page-break-before: always;"></div>

## 6. 保存場所・削除方法

| 内容 | 場所 |
| :---------------------- | :-------------------------------------- |
| 設定・ログ | `%APPDATA%\ikeSlideShow\` |
| AI モデル（オンにした場合） | `%LOCALAPPDATA%\ikeSlideShow\models\` |

削除するときは、`ikeSlideShow.exe` と上の 2 つのフォルダを消してください。レジストリは使っていません。

## 7. あとがき

家族の写真をテレビに映して眺めるために作りました。ゆっくり流れる写真を見ながら、思い出話を楽しんでください。

---

**ikeSlideShow v0.4.0**
*Created by Ike-san*

<div style="page-break-before: always;"></div>

## 更新履歴

<table>
<colgroup><col style="width: 16%;"><col style="width: 18%;"><col style="width: 66%;"></colgroup>
<thead><tr><th>バージョン</th><th>日付</th><th>内容</th></tr></thead>
<tbody><tr><td><strong>v0.2.0</strong></td><td>2026/12/30</td><td>初回リリース</td></tr>
<tr><td><strong>v0.3.0</strong></td><td>2026/12/31</td><td>設定画面のデザインを変更（ダーク表示・数値の入力欄）<br>表示秒数を 2〜60 秒に（以前は 2〜30 秒）<br>再生するモニターを選べるように<br>名前順で、サブフォルダの写真をフォルダごとにまとめて並べるように<br>再生中にフォルダへ追加した写真・動画を、次の周から再生するように<br>AI モデルのダウンロード前に確認を出すように</td></tr>
<tr><td><strong>v0.4.0</strong></td><td>2026/12/31</td><td>英語表示に対応（設定画面の右上のボタンで切り替え。初めて起動したときは Windows の表示言語に合わせる）<br>AI モデルのダウンロードの確認画面を、設定画面と同じデザインに</td></tr></tbody>
</table>

<div style="page-break-before: always;"></div>

<!-- EN_START -->
# ikeSlideShow User Manual

(Target version: v0.4.0)

## 1. Features

ikeSlideShow plays the photos and videos in a folder as a full-screen slideshow on Windows.

* **Slow-moving slideshow**: Each photo slowly zooms and pans in a random direction (Ken Burns effect), with crossfades between photos.
* **Portrait photos and vertical videos look good**: They are shown whole, over a blurred copy of the image.
* **Smartphone photos and videos**: iPhone HEIC photos are supported, and vertical or upside-down phone videos are shown in the correct orientation.
* **Fixes sideways photos automatically**: Sideways photos are detected from the direction of faces and text and shown upright. An AI model can also be used (experimental).
* **Multiple monitors**: You can choose which monitor (a TV, for example) to play on.
* **English / Japanese**: Switch the display language with the button at the top right of the settings screen.
* **No installation**: Just double-click the exe.

<div style="page-break-before: always;"></div>

## 2. System Requirements & Launching

### System Requirements

| Item | Details |
| :------------ | :------------------------------------------------ |
| **OS** | Windows 10 (version 2004 or later) / Windows 11 (64-bit) |
| **Runtime** | .NET 10 Desktop Runtime (you are prompted on first launch if it is missing) |

### Supported Files

| Type | Extensions |
| :-------- | :---------------------------------------------------- |
| Photos | jpg / jpeg / jfif / heic / heif / avif / png / webp / dng / gif / bmp / tif / tiff |
| Videos | mp4 / mov / m4v / 3gp / 3g2 / wmv / avi / mkv / webm / mts / m2ts |

HEIC, AVIF and DNG photos, and iPhone (HEVC) videos, need the Windows extensions from the Microsoft Store ("HEIF Image Extensions", "HEVC Video Extensions", "AV1 Video Extension", "Raw Image Extension", etc.). Files that cannot be read are skipped.

### Launching

No installation is required.

1. Unzip the download and place **`ikeSlideShow.exe`** in any folder.
2. **Double-click to launch.** The settings screen opens.

<div style="page-break-before: always;"></div>

## 3. Settings Screen

<img src="pic/settings.png" style="width: 54mm;">

| Item | Description |
| :------------------------ | :---------------------------------------------- |
| **日本語 / English** | Switches the display language (button at the top right). On first launch, the app follows the Windows display language |
| **Photo & video folder** | The folder to play. Click "Browse..." or drag and drop a folder onto the window (dropping a file selects its folder) |
| **Include subfolders** | Also plays photos and videos in subfolders |
| **Display time** | How long each photo is shown (2–60 seconds) |
| **Motion** | How much the photos zoom and pan (0 = no motion, up to 10) |
| **Order** | By name / Shuffle. By name plays the photos and videos in the folder first, then each subfolder one by one in name order (names are sorted the same way as File Explorer) |
| **Video length** | Full length / Display time only. Videos shorter than the display time pause on the last frame until the display time has passed |
| **Play video sound** | Plays the sound of videos |
| **Repeat** | Starts again from the beginning after the last item |
| **Monitor** | Same monitor as this window / Display 1, 2 ... When only one monitor is connected, this cannot be changed (shown dimmed) |
| **Auto-rotate** | Shows sideways photos upright automatically (see "5. About Auto-Rotation") |
| **Also use AI model (Experimental)** | Also uses an AI model for auto-rotation. The first time you turn it on, you are asked for confirmation; choose "Yes" to download the model (about 80 MB). If you choose "No", it stays off. Not available while auto-rotate is off |

Besides typing a number, you can change the display time and motion by dragging the box up or down or with the mouse wheel (hold Shift to change the display time in steps of 5).

Settings are saved automatically and used the next time you start the app.

<div style="page-break-before: always;"></div>

## 4. Basic Usage

### Step 1: Choose a folder

Click "Browse...", or drag a folder from File Explorer onto the settings screen. The number of photos and videos found is shown below the folder.

### Step 2: Start the slideshow

Click the "Start slideshow (Enter)" button or press **Enter**. The slideshow starts in full screen.

### Step 3: Controls during playback

| Key | Action |
| :---------- | :-------------------------------------------------- |
| **Space** | Pause / resume |
| **← / →** | Previous / next photo |
| **Esc** | Stop and return to the settings screen |

The PC does not go to sleep during the slideshow.

Photos and videos added to the folder during playback are played from the next round (after the last item, when the slideshow starts again from the beginning).

<div style="page-break-before: always;"></div>

## 5. About Auto-Rotation

Photos are first oriented using the orientation recorded by the camera (EXIF). When "Auto-rotate" is on, sideways photos are then detected in this order:

1. **Faces**: The photo is turned so that the faces in it are upright.
2. **Text**: Photos without faces (letters, notes, screenshots, etc.) are turned so that horizontal text reads correctly. Only sideways photos are fixed; upside-down photos, photos with little text and vertical Japanese text are left as they are. This needs Windows with Japanese text recognition.
3. **AI model (experimental, optional)**: Detects sideways photos that faces and text cannot decide (drawings, objects, etc.). The photo is checked in four orientations and is turned only when all four answers agree. Upside-down photos are not detected. Also, when faces suggest turning a photo but the AI says it is already upright, the photo is not turned (this prevents turning photos because of faces in pictures or on banknotes).

Videos are always shown in the correct orientation using the rotation recorded in the file (no setting needed).

### Notes

* Auto-rotation never changes your files. Photos are only turned for display.
* Photos without a clear orientation (fireworks, objects shot from above, etc.) may be turned by mistake. If this bothers you, turn the AI model option off.
* The AI model is [DuarteBarbosa/deep-image-orientation-detection](https://huggingface.co/DuarteBarbosa/deep-image-orientation-detection) (MIT License).

<div style="page-break-before: always;"></div>

## 6. File Locations & Removal

| Content | Location |
| :---------------------- | :-------------------------------------- |
| Settings and log | `%APPDATA%\ikeSlideShow\` |
| AI model (if turned on) | `%LOCALAPPDATA%\ikeSlideShow\models\` |

To remove the app, delete `ikeSlideShow.exe` and the two folders above. The registry is not used.

## 7. Afterword

I made this app to enjoy family photos on the TV. Relax and share memories while the photos slowly drift by.

---

**ikeSlideShow v0.4.0**
*Created by Ike-san*

<div style="page-break-before: always;"></div>

## Update History

<table>
<colgroup><col style="width: 16%;"><col style="width: 18%;"><col style="width: 66%;"></colgroup>
<thead><tr><th>Version</th><th>Date</th><th>Changes</th></tr></thead>
<tbody><tr><td><strong>v0.2.0</strong></td><td>2026/12/30</td><td>Initial release</td></tr>
<tr><td><strong>v0.3.0</strong></td><td>2026/12/31</td><td>New settings screen design (dark theme; number boxes for display seconds and motion strength)<br>Display seconds can now be set from 2 to 60 seconds (previously 2 to 30)<br>You can choose the monitor to play on<br>In name order, photos in subfolders are grouped by folder<br>Photos and videos added to the folder during playback are played from the next round<br>Asks for confirmation before downloading the AI model</td></tr>
<tr><td><strong>v0.4.0</strong></td><td>2026/12/31</td><td>English UI (switch with the button at the top right of the settings screen; on first launch, the app follows the Windows display language)<br>The AI model download confirmation now uses the same design as the settings screen</td></tr></tbody>
</table>
