・C:\Users\ike09\.claude\claude.md 初回起動時と更新あり時は必ず読むこと。


・このclaude.md内の作業記録は、mdファイルの一番後ろにつけること。
作業記録は、上に行くほど新しく、下に行くほど古くすること。（目視しやすさを重視）
また、作業記録は、バージョンの中間値インクリメントもしくは左値インクリメントで消去すること。これは全プロジェクト共通なので、共通claude.mdにメモすること。

---


---

## 作業記録 (v0.4.0 / 2026-12-31)

### BOOTH に登録・公開（プロンプト直接指示）
- 「それでOK」→ https://ike0904.booth.pm/items/9590545 をダウンロード商品で作成。カテゴリ: ソフトウェア、価格 0 円、タグ 10 個、本文は booth_ja.txt、代理購入サービスは「許可しない」（ダウンロード商品は対象外）
- 画像 6 枚（screenshot_inuse_ja → play_landscape → play_portrait → play_crossfade → play_bike → settings_ja）。作品ファイル ikeSlideShow040.zip（10MB 未満なのでこちらから上げた）
- こちらは「下書きで保存する」まで。「公開で保存する」は利用者が押した。公開ページで本文・画像・タグ・作品ファイル（ikeSlideShow040.zip、¥0）を確認（公開日時 2026-12-31 20:08）

### itch.io に登録・公開（プロンプト直接指示）
- 「このままでいい まずはitchから」→ https://ike0904.itch.io/ikeslideshow を作成（Tools、No payments、タグ 10 個、AI disclosure: Code、Custom noun: app、Comments）。まだ Draft
- カバー cover_en.png、スクショ 6 枚（screenshot_inuse_en → play_landscape → play_portrait → play_crossfade → play_bike → settings_en）。itch.io は 1 枚の大きさに上限があり、PNG で 3MB を超える play_crossfade・play_bike は JPG（品質 92）にした
- zip は butler で push（ike0904/ikeslideshow:windows、--userversion 0.4.0）。処理完了を確認
- Public への切り替えは Claude Code の自動モードの安全チェックで止められたため、利用者が編集ページで Public にして保存。公開ページで PUBLISHED を確認

### v0.4.0 リリース・BOOTH / itch.io の材料づくり（プロンプト直接指示）
- 「BOOTHとitch.ioにアップしたい。まずはスクショや説明文などの材料をそろえて。広く使ってほしいので説明もシンプルに」「0.4を作ってからアップして。0.2も0.3もアップしていないのでこれが初回リリースで良い」。公開版のため v0.3.x の作業記録を消去（内容は git 履歴に残っている）
- **ストアの材料**（docs/store/）
  - booth_ja.txt / itch_en.txt: 商品名・一言説明・タグ・本文（できること・使い方・動作環境・内容物・注意・更新履歴）。誰でも分かるよう短く。ストアの更新履歴は v0.4.0「初回公開」のみ
  - 画像: screenshot_inuse_ja/en.png（再生中の画面に設定画面を重ねた 1 枚）、play_landscape / play_portrait（縦長写真＝背景ぼかし）/ play_crossfade（切り替え中）/ play_bike.jpg、settings_ja/en.png、cover_en.png（itch.io のカバー 630×500）
  - 写真はフリー素材（Unsplash の写真を Picsum 経由で取得、人物の顔なし）。出典は photo_credits.txt。撮影用に「パブリックのピクチャ」に置き、撮影後に削除。利用者の設定は退避して元に戻した
  - 撮影はセカンドディスプレイ（DISPLAY1）で再生して画面を取り込み
- **マニュアル更新**（日英）: v0.4.0 に。言語の切り替えを特徴・設定項目に追記。設定画面の画像を撮り直し（英語は settings_en.png、gen_pdf.py が差し替え）。英語の設定項目の表を英語画面の表示に書き直し（日本語ラベルの併記をやめた）。画像を 54mm にして、日英とも設定項目が 1 ページに収まるように。更新履歴に v0.4.0
- **Release publish**: release/ikeSlideShow040（exe・PDF、pdb は削除）と release/ikeSlideShow040.zip。README のダウンロードリンクを v0.4.0 に
- タグ v0.4.0
