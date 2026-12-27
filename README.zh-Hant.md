# AppLayout

[日本語](README.md) · [English](README.en.md) · [简体中文](README.zh-Hans.md) · **繁體中文** · [한국어](README.ko.md) · [Español](README.es.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Português (Brasil)](README.pt.md)

AppLayout 可以儲存 Windows 視窗的位置和大小，並將視窗還原到已儲存的配置。支援多部顯示器和最大化視窗。

在「關於此應用程式」中，可前往 Microsoft Store 評分，或在 GitHub 上建議新功能及回報問題。

## 下載

[從 GitHub Releases 下載最新版本](https://github.com/nekomimiyks/AppLayout/releases/latest)

執行 `AppLayout-Setup.exe` 安裝，再從開始功能表開啟 AppLayout。設定可備份為 JSON 檔案並還原。
安裝程式可以建立桌面捷徑。在設定中開啟自動檢查更新，即可收到 GitHub 新版本通知。按下更新按鈕即可啟動安裝程式。

## 快速開始

1. 將要儲存的視窗移到所需位置，並調整大小。
2. 在 AppLayout 清單中將對應列切換為 **ON**，即可儲存配置。
3. 按一下「套用配置」還原已儲存的配置。開啟「啟用配置」即可自動還原。

將對應列切換為 **OFF** 即可取消登錄。使用「編輯」調整座標或視窗比對規則，「開啟設定」即可切換顯示語言。

可針對不同的顯示器配置分別儲存配置。連接或拔除顯示器後，請等待配置更新，再排列視窗並開啟對應列。回到相同的顯示器配置時，AppLayout 會選用對應的配置。備份包含所有顯示器配置。更新後，舊配置會移入首次偵測到的顯示器配置。

在編輯視窗中直接輸入啟動路徑，或點選「瀏覽」選取 EXE 檔案。如果執行中的應用程式使用不同的路徑，可選擇「使用目前路徑」，然後確認儲存。登入時會先排列已開啟的視窗，首次檢查配置約 10 秒後再啟動仍未執行的已登錄應用程式。

啟動時，AppLayout 會將已最小化的已登錄視窗還原至儲存的位置與大小，僅還原一次。若要保持最小化，請在設定中開啟「啟動時保持最小化」。之後手動最小化的視窗不會再開啟。

## 分割配置

分割配置最多支援 18 欄 × 18 列。重新啟動後再開啟時，每台螢幕都會顯示已儲存的應用程式。

![分割配置](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/zh-Hant/split.png)

1. 從主視窗或系統匣開啟「分割配置」。按 Ctrl + Alt + Z 即可在開啟時選取目前的應用程式。
2. 選取螢幕後，在左側選擇橫列數，在下方選擇直欄數。例如，2列4欄可分成8個區域。
3. 從儲存格內部拖曳到相鄰的儲存格即可合併。將清單中的應用程式拖入區域，視窗會立即移動。
4. 分隔線預設為鎖定。開啟「移動分隔線」後，就能用滑鼠拖曳調整寬度與高度。
5. 在左側清單選取應用程式，對應的區域就會反白顯示。只做選取不會移動視窗。
6. 若要縮小合併區域，請依虛線拖曳選取要保留的格子。以上圖為例，將程式碼編輯器的右側邊緣拖到虛線左側，即可只保留左邊的格子。
7. 將應用程式移至其他區域或選取「移出格子」，空出的區域就會恢復為原來的格子。主視窗中的登錄資料會保留。
8. 選取「排列並儲存」。若所有應用程式皆未登錄，也可選擇「僅排列一次」。按 Ctrl + Z 復原上一步，按 Esc 還原原本的配置。

## 備份和還原設定

在舊電腦上開啟設定，選擇**備份設定**並儲存 JSON 檔案。將檔案複製到新電腦，選擇**從備份還原**。重新啟用自動配置前，請檢查螢幕。

## 介面截圖

![主介面（深色模式）](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/zh-Hant/main-dark.png)

![主介面（淺色模式）](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/zh-Hant/main-light.png)

![設定與備份](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/zh-Hant/settings-backup.png)

點選主視窗右下角的「關於 AppLayout」即可查看目前版本及開發者發佈的應用程式。若無法開啟 Microsoft Store 應用程式，會在預設瀏覽器中開啟清單。


## 從原始碼建置

在 Windows PowerShell 中執行下列命令。Windows 的 .NET Framework 編譯器會產生 `AppLayout.exe`。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## 授權條款

[MIT License](LICENSE) · [隱私權政策](docs/PRIVACY.md)
