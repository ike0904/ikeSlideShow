# ikeSlideShow

フォルダ内の写真・動画を、ゆっくり動くスライドショー（Ken Burns 効果）で全画面再生する Windows アプリです。

English summary is at the bottom.

## ダウンロード

[ikeSlideShow030.zip をダウンロード](https://github.com/ike0904/ikeSlideShow/raw/main/release/ikeSlideShow030.zip)（v0.3.0、`release/` フォルダ）。zip にはマニュアル（`ikeSlideShow_manual.pdf`、日本語・英語）も入っています

インストール不要です。zip を展開し、中の `ikeSlideShow.exe` をダブルクリックすると起動します。

### 動作環境

- Windows 10 (バージョン 2004 以降) / Windows 11
- [.NET 10 デスクトップ ランタイム](https://dotnet.microsoft.com/download/dotnet/10.0)（未インストールの場合、初回起動時に案内が出ます）

## 主な機能

- **Ken Burns 効果**: 写真ごとにズーム・移動の方向をランダムに変えて、ゆっくり動かします
- **クロスフェード**: 写真と写真のあいだを滑らかに切り替えます
- **縦長写真・縦動画**: 切り抜かずに全体を表示し、背景にぼかした画像を敷きます
- **写真の向き**: EXIF の回転情報を自動で反映します
- **自動回転**（任意）: 横倒し・逆さまの写真を、Windows 標準の顔検出で見つけて正しい向きに直します。顔が写っていない文字だけの写真（手紙・メモ・スクリーンショットなど）は、Windows 標準の文字認識（OCR）で横倒しを直します。試験的に、写真の向きを当てる AI モデルも使えます（絵や物の写真の横倒しも直せます）
- **再生中のフォルダの変化**: 再生中にフォルダへ追加・削除した写真・動画は、次の周から反映します
- **動画再生**: 最後まで再生するか、表示秒数だけ再生するかを選べます。音の ON/OFF も選べます。iPhone などの縦動画・逆さま動画は、ファイルの回転情報を読んで正しい向きで表示します
- 再生中はパソコンがスリープしません

### 対応ファイル

| 種類 | 拡張子 |
|:---|:---|
| 写真 | jpg / jpeg / jfif / heic / heif / avif / png / webp / dng / gif / bmp / tif / tiff |
| 動画 | mp4 / mov / m4v / 3gp / 3g2 / wmv / avi / mkv / webm / mts / m2ts |

HEIC・AVIF・DNG などは、Windows の拡張機能（Microsoft Store の「HEIF 画像拡張機能」「HEVC ビデオ拡張機能」「AV1 Video Extension」「Raw Image Extension」など）が入っている必要があります。読めない写真は飛ばして次へ進みます。

## 使い方

1. 「参照...」で写真・動画の入ったフォルダを選びます（フォルダを設定画面にドラッグ＆ドロップしても選べます）
2. 必要に応じて設定を変えます
3. 「スライドショー開始」を押します

### 設定項目

| 項目 | 内容 |
|:---|:---|
| English / 日本語 | 表示の言語を切り替えます（右上のボタン。日本語表示のときは「English」、英語表示のときは「日本語」と出ます）。初めて起動したときは Windows の表示言語に合わせます |
| サブフォルダも含める | 選んだフォルダの中のフォルダも対象にします |
| 表示秒数 | 写真 1 枚を表示する秒数（2〜60 秒）。入力欄は上下ドラッグ・マウスホイールでも変えられます（Shift で 5 秒刻み） |
| 動きの強さ | Ken Burns 効果の強さ（0 = 動かさない 〜 10）。上下ドラッグ・マウスホイールでも変えられます |
| 順番 | 名前順 / シャッフル |
| 繰り返し | 最後まで再生したら最初に戻ります |
| 動画の音 | 動画の音を再生します（初期値: OFF） |
| 動画の長さ | 最後まで再生 / 表示秒数だけ再生（初期値: 最後まで再生） |
| 再生するモニター | スライドショーを出すモニター（初期値: 設定画面と同じモニター）。モニターが 1 台のときは選べません |
| 自動回転 | 横倒しの写真を自動回転します（初期値: OFF）。顔の向きで判定し、顔が写っていない写真は文字の向きで判定します。文字での判定は横倒し（90°）だけで、逆さま・文字が少ない写真・縦書きは回転しません（文字の判定には日本語の文字認識が入った Windows が必要） |
| AI モデルでも判定（試験的） | 顔・文字で判定できない写真の横倒しを、写真の向きを当てる AI モデルで判定します（初期値: OFF）。初めてオンにしたときに確認のダイアログが出て、「はい」を選ぶと約 80MB のモデルをダウンロードします（「いいえ」ならチェックは外れます。保存先: `%LOCALAPPDATA%\ikeSlideShow\models\`）。写真を 4 方向に回して判定し、4 回とも一致したときだけ回します。逆さまの判定は誤りが多いため使いません。顔検出が回すと判定しても、AI が正しい向きと判定した写真は回しません。物を真上から撮った写真など、向きがはっきりしない写真を回してしまうことがあります |

設定は次回起動時のために `%APPDATA%\ikeSlideShow\settings.json` に保存されます。

設定画面で **Enter キー** を押すと、スライドショーを開始できます（「スライドショー開始 (Enter)」ボタンと同じ）。

### 再生中の操作

| キー | 動作 |
|:---|:---|
| スペース | 一時停止 / 再開 |
| ← / → | 前の写真 / 次の写真 |
| Esc | 終了して設定画面に戻る |

## ビルド方法（開発者向け）

.NET 10 SDK が必要です。

```
dotnet build ikeSlideShow.sln
```

動作確認用の `dist/ikeSlideShow.exe` が作られます（ikePon と同じ。DLL も同じフォルダに並びます。`dist/` は git では管理しません）。

配布用は Release で publish します。単一ファイルの exe になるのは publish のときだけです。`release/ikeSlideShow{バージョン}/`（例: v0.3.0 → `ikeSlideShow030`）に出して、フォルダごと zip にします（リリース版は `release/` で管理します）。

```
dotnet publish src/ikeSlideShow -c Release -o release/ikeSlideShow030
```

---

## English

ikeSlideShow is a Windows app that plays the photos and videos in a folder as a full-screen slideshow with a slow pan-and-zoom (Ken Burns) effect.

- **Download**: [ikeSlideShow030.zip](https://github.com/ike0904/ikeSlideShow/raw/main/release/ikeSlideShow030.zip) (v0.3.0) — no installation needed; unzip and run `ikeSlideShow.exe`. The zip includes the manual (`ikeSlideShow_manual.pdf`, Japanese and English)
- **Requirements**: Windows 10 (2004 or later) / Windows 11, [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)
- **Features**: Ken Burns motion, crossfade, blurred background for portrait photos and vertical videos, EXIF orientation, optional AI auto-rotation of sideways photos (Windows built-in face detection, and OCR for text-only photos, plus an experimental AI orientation model that is downloaded on first use), video playback (full length or display seconds, optional sound, correct orientation for rotated phone videos)
- **Controls**: Enter on the settings screen = start slideshow; Space = pause/resume, ← / → = previous/next, Esc = exit
- **Language**: The app is in English or Japanese. It follows the Windows display language on first launch; switch with the "English" / "日本語" button at the top right of the settings screen (from v0.3.1).

---

## Credits

- AI orientation model: [DuarteBarbosa/deep-image-orientation-detection](https://huggingface.co/DuarteBarbosa/deep-image-orientation-detection) (MIT License)
