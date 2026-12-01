# RingPocket

[English](../README.md) · [Русский](README.ru.md) · [Español](README.es.md) · [Português (Brasil)](README.pt-BR.md) · [Deutsch](README.de.md) · [简体中文](README.zh-CN.md) · [日本語](README.ja.md)

RingPocket は Windows 11 x64 のデスクトップ上でショートカットを円形グループにまとめます。中心を押したままアプリを指し、離すと起動します。グループは別々のモニターに配置できます。

## インストールと操作

[最新版](https://github.com/MaximusStalsky/RingPocket/releases/latest)をダウンロードします。現在のユーザー用に Setup EXE を実行するか、ZIP を展開してエクスプローラーから `RingPocket.exe` を開きます。通知領域の RP をダブルクリックするとグループを表示し、まだなければ最初のグループを作成します。インストーラーはデスクトップの右クリックメニューの「その他のオプションを表示」にも作成コマンドを追加します。`.lnk` または `.url` を中心にドラッグします。中心を押したままアイコンを指して離します。中心に戻すか Esc を押すとキャンセルします。

アプリとインストーラーは英語、ロシア語、スペイン語、ブラジルポルトガル語、ドイツ語、簡体字中国語、日本語に対応しています。最初の画面は既定で英語です。アプリの言語は **設定 → 言語** から再起動せずに変更できます。

Ctrl を押しながら中心をドラッグするとグループをモニター間で移動できます。右クリックメニューで名前、スタイル、PNG/ICO アイコンを変更できます。編集モードではドラッグして並べ替え、ホイールでページを切り替えます。ショートカットをグループの外からデスクトップへドラッグすると戻せます。Esc でキャンセルします。

既定ではショートカットをコピーします。設定で個人用デスクトップからの移動を有効にすると、グループを保存しコピーを確認した後に元ファイルを削除します。パブリックデスクトップのショートカットは残ります。グループ、位置、コピーは `%LOCALAPPDATA%\Orbit` に保存されます。フォルダー全体をバックアップしてください。起動引数と作業ディレクトリは維持されます。同名ファイルがある場合は番号を付けます。Windows の自動整列で位置が変わる場合があります。アンインストール時はエクスプローラー連携が削除され、グループは残ります。

設定で **グループの中心をデスクトップのアイコングリッドに揃える** を有効にすると、グループの作成時や Ctrl を押しながらドラッグして離したときに、移動先のモニターで最も近い空きマスに中心が揃います。初期設定ではオフです。

## RingPocket の更新

[最新版のリリースページ](https://github.com/MaximusStalsky/RingPocket/releases/latest)から **EXE インストーラー**をダウンロードし、前回と同じ Windows アカウントで実行して上書きインストールします。各グループはそれぞれのモニター上の元の位置に残り、グループ内のショートカットとその並び順も引き継がれます。

## ビルドとプロジェクト

Windows PowerShell で `./build.ps1` を実行します。[ビルドガイド](https://github.com/MaximusStalsky/RingPocket/blob/main/docs/BUILD.md)、テスト、[更新履歴](https://github.com/MaximusStalsky/RingPocket/blob/main/CHANGELOG.md)を参照してください。各リリースには SHA-256 チェックサムが付属します。構想と保守：[MaximusStalsky](https://github.com/MaximusStalsky)。issue と pull request を歓迎します。ライセンス：[GPL-3.0-only](../LICENSE)、© 2026 MaximusStalsky。
