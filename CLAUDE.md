・C:\Users\ike09\.claude\claude.md 初回起動時と更新あり時は必ず読むこと。


・このclaude.md内の作業記録は、mdファイルの一番後ろにつけること。
作業記録は、上に行くほど新しく、下に行くほど古くすること。（目視しやすさを重視）
また、作業記録は、バージョンの中間値インクリメントもしくは左値インクリメントで消去すること。これは全プロジェクト共通なので、共通claude.mdにメモすること。

---


---

## 作業記録 (v0.2.0 / 2026-12-30)

### リリース版の置き場所を release/ に（プロンプト直接指示。ikePon v3.1.0 の作業中に）
- 「release フォルダを作ってリリースバージョンはそちらで管理することにしたい。過去のものも移動して。これは他のアプリでも共通。ikeSlideShow もそうしておいて」→ dist/ikeSlideShow020 と zip を release/ へ git mv。dist/ はビルドの出力先として .gitignore に（csproj の OutputPath / PublishDir は dist のまま、配布用の publish は -o release/ikeSlideShow{版}）
- gen_pdf.py の PDF のコピー先を release/ikeSlideShow{版} に。README のダウンロードリンク（raw/main/release/ikeSlideShow020.zip）とビルドの説明を release/ に
- ソースは変えていないのでバージョンは v0.2.7 のまま。共通の claude.md のフォルダ構成も release/ に直した

### v0.2.7 設定画面の見た目を ikePon の詳細設定にそろえる・再生するモニターを選べるように（プロンプト直接指示）
- 「見た目を ikePon の詳細設定と同じにして」→ ikePon のパッド詳細設定と同じに: 背景 #212121・白文字・白いタイトルバー（DWM）、項目名 130 幅の行、#383838 の区切り線、入力欄・プルダウンは高さ 24 のダーク、補足は 10pt の #AAAAAA、開始ボタンは OK と同じ青
  - 表示秒数・動きの強さはスライダーをやめて ikePon と同じ数値欄に（上下ドラッグ・ホイール・秒数は Shift で 5 刻み、Enter で確定して開始ボタンへ）。表示秒数の範囲は ikePon と同じ 2〜60 秒に（以前は 2〜30）
  - AI モデルの行は自動回転がオフのとき薄く表示（ikePon と同じ）
- 「2 画面だとどっちに出る？再生モニターを選べるように。1 画面のときはグレーアウト」→ それまでは設定画面があるモニターに出ていた。「再生するモニター」（設定画面と同じモニター / ディスプレイ N）を追加（Monitors.cs、設定は AppSettings.Monitor にデバイス名で保存）。1 台のときは選べず薄く表示し、選んでいたモニターは設定に残す（つなぎ直したら元に戻る）。画面に戻るたびに一覧を読み直す
- README の設定項目を更新。マニュアル（設定画面の画像）は次の公開版で更新する
- 検証: 2 画面（DISPLAY2 メイン・DISPLAY1 上）で DISPLAY1 を選ぶと 0,-1080〜1920,0 に全画面で出ること。1 画面のグレーアウトはこの PC では未確認

### v0.2.6 出力先を ikePon と同じ dist\ に（プロンプト直接指示）
- 「今の exe がどこにあるか分からない。ikePon に合わせて dist 内に」「build フォルダは ikePon にはない」「単一 exe はリリース版のみ。ikePon と同じ」
- OutputPath / PublishDir を ..\..\dist\ に（Debug は dist\ikeSlideShow.exe、DLL も dist\ 直下に並ぶ。ikePon と同じ）。ビルドのたびに build\publish\ へ単一 exe を作っていた処理を削除。単一 exe は Release の publish（dotnet publish -c Release -o dist/ikeSlideShow{バージョン}）のときだけ
- build\ フォルダ（bin・publish、git 管理外のビルド出力だけ）を削除。README のビルド方法を書き換え
- 検証: dotnet build で dist\ikeSlideShow.exe（v0.2.6）ができ、起動すること。リリースの publish はまだしていない

### v0.2.5 サブフォルダを含む名前順（ikePon からの指示）
- それまでは見つけた写真・動画をフルパスの名前順に並べていたため、同じ階層のファイルとサブフォルダが混ざっていた（例: 01.jpg → 2日目\a.jpg → 10.jpg）
- MediaScanner.Scan を、各フォルダでまずそのフォルダの写真・動画を名前順に、そのあとサブフォルダを名前順に 1 つずつ（中身をまとめて）並べるように変更（案 A）。名前の比べ方はエクスプローラーと同じ（StrCmpLogicalW）。ジャンクション・シンボリックリンクのフォルダはたどらない。隠し・システムのファイルとフォルダは今までどおり飛ばす
- ikeSlideShow アプリの名前順も同じく変わる。シャッフルは変わらない
- 検証: テスト用フォルダで 01.jpg, 10.jpg, b.jpg, 2日目\a.jpg, 2日目\z.jpg, A2\x.png, A10\y.png, 夜\c.jpg, 夜\サブ\d.jpg の順

### v0.2.4 1 周で止める（ikePon からの指示: スライドショーのパッドの「そのまま終了」「次のPICを再生」）
- SlideShowView に StopAtLapEnd と LapEnded を追加。true なら周の最後の 1 枚の表示秒数が終わったところ（動画は終わったところ）で次の周へ進まず、その 1 枚を出したまま LapEnded を 1 回呼ぶ。消すのは呼び出し側（ikePon がフェードアウト・カット）。途中で false にすれば次の周へ進む
- ikeSlideShow アプリの動きは変わらない（StopAtLapEnd を使わない）。バージョン番号だけ部品とそろえて 0.2.4 に
- 検証: ikePon で 3 枚のフォルダが 3 枚目のあとで止まり、LapEnded から次のパッドへ進むことを確認

### v0.2.3 ikePon 連携のための部品の追加・周ごとのフォルダ読み直し（プロンプト直接指示）
- SlideShowView に Position / Count / PositionChanged（今の周での番目・枚数）、JumpTo（今の周の番目へ。シャッフルならシャッフルした順番での番目）、Pause / Resume（始まる前に呼べば一時停止のまま始まる）を追加
- 「再生中、フォルダに画像が追加されたらどうなるか」→ それまでは開始時に 1 回読むだけだった。Rescan を追加し、周の最後の 1 枚を出したときに次の周をフォルダの最新の中身で作り直すようにした（ikeSlideShow アプリ・ikePon の両方で有効）
  - 再生順を項目の番号ではなく項目そのもので持つように変更（周ごとに数が変わっても前へ戻る・番目の表示が狂わない）
  - 検証: 2 枚のフォルダに再生中 1 枚追加 → 2 周目から 3 枚（1/3〜3/3）。番目へのジャンプ・一時停止中は進まないことも確認。表示時間の回帰テストも変化なし

### v0.2.2 スライドショーの再生部分を共有部品 IkeSlideShow.Core に切り出し（プロンプト直接指示: ikePon との連携）
- 「ikePon のスクリーンに出す連携（スタンバイ中・パッド・AI 判定も）」のため、再生部分を `src/IkeSlideShow.Core/`（クラスライブラリ、net10.0-windows10.0.19041.0）に切り出した
  - 移したもの: AutoRotator / FaceFinder / TextOrienter / OrientationModel / VideoRotation / ImageLoader / MediaScanner / SlideLayer、新規 SlideShowView（旧 SlideShowWindow の再生処理）、SlideShowOptions、AppLog（出し先を Sink で差し替え可能に）
  - SlideShowView: Grid を継承。Start / Stop / TogglePause / Navigate、最後まで再生したら Finished。表示サイズは自分の大きさを使い、変わったら追従。OSD は ShowOsd で消せる
  - アプリ側の SlideShowWindow は全画面・キー操作・スリープ抑止だけを持ち、SlideShowView を表示する
- 検証: 切り出し前と同じ結果（表示秒数 4 秒で 1 秒の動画 4.3 秒・5 秒の動画は最後まで、写真の端は画面外、顔写真の最大ズーム 1.078）

### v0.2.1 自動回転の文言・マニュアル表紙（プロンプト直接指示）
- 「自動回転のオプション、２つともAIと書いてあって区別がつかない」→ 1 つ目を「横倒しの写真を自動回転する (顔・文字の向きで判定)」に（「AIで」を削除）。2 つ目「AIモデルでも向きを判定する (試験的)」はそのまま
- 「PDF いけスライドショーじゃなくてイケスライドショー」→ マニュアル表紙を修正。設定画面の画像を撮り直し、PDF を再作成
- README の「AI 自動回転」の表記も「自動回転」に
- gen_pdf.py のコピー先を csproj のバージョンから決めるようにした（公開版でないときはリリースフォルダが無いのでコピーしない）

### v0.2.0 リリース（プロンプト直接指示）
- 初回の公開リリース。公開版のため v0.1.x の作業記録を消去（内容は git 履歴に残っている）
- 公開版なのでデバッグ用のログを削除（自動回転した写真の記録、AI モデルのダウンロード完了の記録）。エラーのログは残した
- **マニュアル作成**（日英）: テンプレートから `docs/ikeSlideShow_manual.md` / `.pdf` を作成。設定画面の画像は `docs/pic/settings.png`（公開用に一般的なフォルダを設定して撮影）。更新履歴は「v0.2.0 初回リリース」のみ
  - 表の列の幅を調整（短い項目は狭く、説明は広く）。更新履歴の表は pandoc が幅を反映しないため HTML の表にした
- **Release publish**: `dotnet publish -c Release -p:PublishDir=../../dist/ikeSlideShow020/`。PDF を入れて `dist/ikeSlideShow020.zip` を作成
- 初回リリースのため、以前置いていた `dist/ikeSlideShow012/` と zip（v0.1.2）を削除。README のダウンロードリンクを v0.2.0 に
