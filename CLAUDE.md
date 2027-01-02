・C:\Users\ike09\.claude\claude.md 初回起動時と更新あり時は必ず読むこと。


・このclaude.md内の作業記録は、mdファイルの一番後ろにつけること。
作業記録は、上に行くほど新しく、下に行くほど古くすること。（目視しやすさを重視）
また、作業記録は、バージョンの中間値インクリメントもしくは左値インクリメントで消去すること。これは全プロジェクト共通なので、共通claude.mdにメモすること。

---


---

## 作業記録 (v0.4.0 / 2026-12-31)

### 利用者が消した古いリリースを git からも消す ※プロンプト直接指示（2027-01-03）
- 「古いリリースはこちらで消すことがある。消した場合は git からも消して。他のアプリも同様」→ 全プロジェクトを調べ（ikeSlideShow は消えたものなし）、手元で消えていたのは ikePon だけ（release/ の ikePon270・290・300・310・320・330・340 のフォルダと 300・310・320・340 の zip）。git add -u release でコミット＆プッシュ。共通の claude.md にも書いた

### ストアの材料を tmp/store へ・紹介動画を公開 ※プロンプト直接指示（2027-01-03）
- 「姉妹品の紹介は商品ではなく YouTube へのリンクに」→ 説明の姉妹品の行を ikePon の紹介動画（日本語 https://youtu.be/F6jrMyw5mOM 、英語 https://youtu.be/eyeJQWQRJRE ）に。YouTube 内のリンクは https:// 付きで保存できた
- 「それが終わったら公開して良い」→ 日英 2 本を公開に切り替え（K4nqyMu6ZEU・RBnBeGcm0PA）
- 「docs/store の内容は tmp 内に移動して。git 共有したくないため。他のアプリも同様。メモっておいて」→ docs/store/ を tmp/store/ へ移し、git の管理から外した（git rm --cached。過去の履歴には残っている）。共通の claude.md のストアの項にも「tmp/store に置く。docs/store には置かない」と書いた

### 紹介動画を YouTube に非公開でアップロード ※プロンプト直接指示（2027-01-02）
- 「非公開で日本語英語ともに YouTube に。文面は任せる。サムネイルは私の画像を使わず一般向けにシンプルに」「詳しくない一般人にやさしいソフトだということを強調」
- サムネイルを作り直し（tmp/promo_video/thumb/make_thumb.py ja|en。設定画面は外し、フリー素材の写真 3 枚と文字だけ）: 「パソコンが苦手でも / かんたん / スライドショー」「No Skills Needed / Easy / Slideshow」＋ 無料・Windows のバッジ
- 題名・説明・タグ・設定は docs/store/youtube_ja.txt・youtube_en.txt（新規）。説明は「くわしくなくても大丈夫」「使い方は 2 ステップ」を先頭に。URL は ikePon と同じく https:// を外した文字（チャンネルが 1 回限りの確認をしていないため）
- Chrome の YouTube Studio から非公開でアップロード（10 MB 未満に 2 パスで詰めた tmp/promo_video/upload/）。日本語 https://youtu.be/K4nqyMu6ZEU 、英語 https://youtu.be/RBnBeGcm0PA 。サムネイル・タグ・子ども向けでない・AI の使用「いいえ」（実在の人物の偽装などに当たらない。BGM は利用者の自作曲）・言語（日本語 / 英語）・カテゴリ（科学と技術）

### YouTube 用の紹介動画: 手直し 2・英語版 ※プロンプト直接指示（2027-01-02）
- 「『向き』を尻下がりに」→ ムキオを頭高（アクセント 1）に
- 「画面の下半分に隙間が多すぎる。全体を下げ、上下のスキマをおおむね均等に。説明テキストは適宜」→ compose.py の DY = 70（モニターの枠・機能名・設定画面・キーを 70 下げる。録画の切り出しは SETR_REC のまま）、字幕は真ん中 940（ほぼ元の位置）。上 110・下 約 120 に
- 「英語版も作ってみて」→ tmp/promo_video/ikeslideshow_promo_en.mp4（86.2 秒）。英語の画面で撮り直し（run_record.ps1 -Lang en → rec_en/。フォルダ名は Memories、エクスプローラーは Windows が日本語なので日本語のまま）。声は ikePon の英語版と同じ Kokoro TTS の am_michael（make_narration_en.py、モデルは ikePon の tmp/promo_video/kokoro を使う。ikeSlideShow はイケ + slideshow の音素）。音声認識で全文が台本どおり（名前は「Ica / iKe SlideShow」と聞こえる）
- 合成は compose.py en（字幕・絵は Segoe UI、機能名・キーの説明・エンドカードは英語、エンドカードは itch.io を先に、クレジットは Kokoro）。音量は日本語版 -18.6 LUFS・英語版 -18.8 LUFS

### YouTube 用の紹介動画（日本語版）※プロンプト直接指示（2027-01-02）
- 手直し（「開始」と最後の「イケスライドショーは」が関西弁、「編集はいりません」が「編集入りません」に聞こえる、BGM を自作曲 E3F-41 に）: 「開始」を平板に、最後の「イケスライドショーは」を「ショ」の後で下がる形に。「編集はいりません」は VOICEVOX が「は」を後ろにつけて「ハイリマセン」と読んでいたので、読ませる文を「要りません」に（字幕はそのまま）。BGM は E3F-41.mp3（音量は前の曲とほぼ同じなのでそのまま）、エンドカードのクレジットを「動画: Mixkit」に。前の版は tmp/promo_video の *_v1 に残した
- 「ikePon を参考に YouTube 用動画を。まずは日本語。一般向けに」「人物入りのフリー素材（海外）を混ぜて、動画も入れて」「姉妹品なので雰囲気は似せて」→ tmp/promo_video/ikeslideshow_promo_ja.mp4（82.2 秒、1920×1080。tmp は git の外）とサムネイル tmp/promo_video/thumb/thumb_ja.png
- 見た目は ikePon の v6 にそろえた: 紺の背景・右上の機能名・下の帯の字幕・押したキーの表示・赤の枠・エンドカード（BOOTH / itch.io の URL、姉妹品 ikePon）。左に再生の画面（モニターの枠に 1280×720）、右に設定画面を並べて 1 画面に。場面 1（タイトル）・9（使う場面）は全画面
- 台本 10 場面（紹介・使い方・ゆっくり動く・縦長の写真・動画・自動回転・再生中のキー・設定・使う場面・入手先）。ナレーションは ikePon と同じ VOICEVOX:四国めたん（make_narration.py。東京式に寄せる処理・音声認識の確かめは ikePon のもの）。「スライドショー開始」「ぼかした」が聞き取りにくかったので句を分け・文を変え、全文が台本どおりに認識されることを確認
- 素材（credits.txt）: 写真 = Burst（人物入り 13 枚）＋ Unsplash 1 枚、動画 = Mixkit 3 本（縦動画 1 本）、BGM = Mixkit「Happy Home」。いずれも商用利用可・クレジット不要。1 枚は横倒しにして置き、顔の向きで自動でまっすぐになる所を見せた
- 収録は run_record.ps1 → record_demo.py（v0.4.0 の Release、上のモニター DISPLAY1 で再生）。素材は撮影中だけ C:\Users\Public\Pictures\思い出 に置いて撮影後に削除、利用者の設定は退避して元に戻した。合成は compose.py
- Chrome の拡張は JavaScript の実行の許可が取れず、素材は curl で取れるサイト（Burst・Mixkit）から集めた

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
