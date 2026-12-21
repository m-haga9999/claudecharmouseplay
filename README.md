# claudecharmouseplay

オレンジのドット絵キャラクター「Clawd」と、マウスで遊べる Windows 用アプリ「Clawd とあそぶ」です。音は出ません。

## あそびかた

| 操作 | Clawd の反応 |
|---|---|
| ウィンドウの中でマウスを動かす | マウスのほうへ歩いてくる |
| Clawd をクリック | ジャンプ（星が出る） |
| Clawd をダブルクリック | くるっと一回転 |
| Clawd の上でボタンを押さずにマウスを動かす | なでなで（目を細めてハートが出る） |
| Clawd をドラッグ | 持ち上げてぶらぶら、離すと投げられてバウンド |
| 強く投げる | 着地で目を回す |
| 空いている所をクリック | おやつが落ちてきて、歩いて食べに行く |
| マウスホイール | Clawd の大きさを変える |
| 25 秒マウスを触らない | 「z z z」と眠る。マウスを動かすと起きる |
| 右クリック | 最前面に表示・おやつをばらまく・真ん中に戻す・終了 |

左上に「おやつ」「なでなで」の回数が出ます。ウィンドウの位置と大きさ、Clawd の大きさは次回も引き継がれます。

## ビルド

Windows に標準で入っている C# コンパイラ（.NET Framework 4）を使うので、追加のインストールは不要です。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

`bin\ClawdPlay.exe` ができます。

## インストール / アンインストール

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

`%LOCALAPPDATA%\Programs\ClawdPlay` に配置し、スタートメニューに「Clawd とあそぶ」を追加して起動します。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\uninstall.ps1
```

※ ファンが作った非公式のアプリです。
