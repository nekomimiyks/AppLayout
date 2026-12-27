# AppLayout

[日本語](README.md) · [English](README.en.md) · **简体中文** · [繁體中文](README.zh-Hant.md) · [한국어](README.ko.md) · [Español](README.es.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Português (Brasil)](README.pt.md)

AppLayout 可以保存 Windows 窗口的位置和大小，并将窗口恢复到已保存的布局。支持多显示器和最大化窗口。

在“关于此应用”中，可以前往 Microsoft Store 评价应用，或在 GitHub 上建议新功能和报告问题。

## 下载

[从 GitHub Releases 下载最新版本](https://github.com/nekomimiyks/AppLayout/releases/latest)

运行 `AppLayout-Setup.exe` 安装，然后从开始菜单打开 AppLayout。设置可备份为 JSON 文件并还原。
安装程序可以创建桌面快捷方式。在设置中开启自动检查更新，即可收到 GitHub 新版本通知。点击更新按钮即可启动安装程序。

## 快速开始

1. 将要保存的窗口移动到所需位置，并调整大小。
2. 在 AppLayout 的列表中将对应行设为 **ON**，即可保存布局。
3. 单击「应用布局」恢复已保存的布局。打开「启用布局」即可自动恢复。

将对应行设为 **OFF** 即可取消登记。使用「编辑」调整坐标或窗口匹配规则，「打开设置」即可切换显示语言。

可以为不同的显示器配置分别保存布局。连接或断开显示器后，请等待配置更新，再排列窗口并开启对应行。恢复相同配置时，AppLayout 会选用对应的布局。备份包含所有配置。升级后，旧布局将归入首次检测到的配置。

在编辑窗口中直接输入启动路径，或点击“浏览”选择 EXE 文件。如果运行中的应用使用不同的路径，可选择“使用当前路径”，然后确认保存。登录时会先排列已打开的窗口，首次检查布局约 10 秒后再启动仍未运行的已注册应用。

启动时，AppLayout 会将已最小化的已注册窗口恢复到保存的位置和大小，仅恢复一次。若要保持最小化，请在设置中开启“启动时保持最小化”。之后手动最小化的窗口不会再次打开。

## 分区布局

新增分区布局，最多支持18列×18行。调整布局时，正在运行的应用窗口会实时移动和缩放。

![分区布局](https://raw.githubusercontent.com/nekomimiyks/AppLayout/dd06858d45e80542019d2c39163278e480d8cae4/zh-Hans/split.png)

1. 从主窗口或系统托盘打开“分区布局”。按 Ctrl + Alt + Z 可在打开时选中当前应用。
2. 选择显示器，在左侧选择行数，在下方选择列数。例如，2行4列可分成8个区域。
3. 从一个单元格内部拖到相邻单元格即可合并。将列表中的应用拖入区域，窗口会立即移动。
4. 分隔线默认锁定。开启“移动分隔线”后，可用鼠标拖动调整宽度和高度。
5. 选择“排列并保存”。如果所有应用都未注册，也可以选择“仅本次排列”。按 Ctrl + Z 撤销上一步，按 Esc 恢复原来的布局。

## 备份和还原设置

在旧电脑上打开设置，选择**备份设置**并保存 JSON 文件。将文件复制到新电脑，选择**从备份还原**。重新启用自动布局前，请检查显示器。

## 界面截图

![主界面（深色模式）](https://raw.githubusercontent.com/nekomimiyks/AppLayout/dd06858d45e80542019d2c39163278e480d8cae4/zh-Hans/main-dark.png)

![主界面（浅色模式）](https://raw.githubusercontent.com/nekomimiyks/AppLayout/dd06858d45e80542019d2c39163278e480d8cae4/zh-Hans/main-light.png)

![设置与备份](https://raw.githubusercontent.com/nekomimiyks/AppLayout/dd06858d45e80542019d2c39163278e480d8cae4/zh-Hans/settings-backup.png)

点击主窗口右下角的“关于 AppLayout”可查看当前版本和开发者发布的应用。无法打开 Microsoft Store 应用时，将在默认浏览器中打开列表。


## 从源代码构建

在 Windows PowerShell 中运行以下命令。Windows 的 .NET Framework 编译器会生成 `AppLayout.exe`。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## 许可证

[MIT License](LICENSE) · [隐私政策](docs/PRIVACY.md)
