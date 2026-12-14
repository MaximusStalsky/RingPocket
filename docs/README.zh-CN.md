# RingPocket

[English](../README.md) · [Русский](README.ru.md) · [Español](README.es.md) · [Português (Brasil)](README.pt-BR.md) · [Deutsch](README.de.md) · [简体中文](README.zh-CN.md) · [日本語](README.ja.md)

RingPocket 在 Windows 11 x64 桌面上将快捷方式整理成环形组。按住组中心，将指针移到应用图标后松开即可启动。不同组可以放在不同显示器上。

## 安装和使用

下载[最新版本](https://github.com/MaximusStalsky/RingPocket/releases/latest)。运行 Setup EXE 为当前用户安装；也可解压 ZIP，通过资源管理器运行 `RingPocket.exe`。双击通知区域的 RP，显示各组或创建第一个组。安装程序还会在桌面右键菜单的“显示更多选项”中添加创建组的命令。将 `.lnk` 或 `.url` 快捷方式拖到中心。按住中心，指向图标并松开。返回中心或按 Esc 取消。

应用和安装程序支持英语、俄语、西班牙语、巴西葡萄牙语、德语、简体中文和日语。首次界面默认使用英语。在 **设置 → 语言** 中更改应用语言，无需重启。

按住 Ctrl 拖动中心可在显示器之间移动组。中心的右键菜单可修改名称、样式和 PNG/ICO 图标。在编辑模式下拖动图标以调整顺序，滚轮切换页面。将快捷方式拖出组并放到桌面可将其移回；Esc 取消。

默认复制快捷方式。可在设置中启用从个人桌面移动：只有保存组并验证副本后才删除原件。公共桌面的快捷方式会保留。组、位置和快捷方式副本保存在 `%LOCALAPPDATA%\Orbit`；请备份整个文件夹。启动参数和工作目录会保留。返回时若文件名冲突会添加数字；Windows 自动排列可能改变位置。卸载会移除资源管理器集成并保留组数据。

在设置中启用 **将组中心对齐到桌面图标网格**。创建组或按住 Ctrl 拖动组后松开鼠标时，组中心会对齐到目标显示器上最近的空闲网格位置。此选项默认关闭。

收起的组位于应用窗口后方。按住组中心或选择 **编辑**，即可将整个组置于其他窗口上方。RingPocket 会记住每个组所在的显示器及其位置，以便在 Windows 重新分配显示器编号后恢复布局。

## 更新 RingPocket

从[最新版本页面](https://github.com/MaximusStalsky/RingPocket/releases/latest)下载 **EXE 安装程序**，使用原来的 Windows 账户运行，直接覆盖安装即可。所有组都会保留在各显示器上的原位置，每个组中的快捷方式及其排列顺序也会保留。

## 构建和项目

在 Windows PowerShell 中运行 `./build.ps1` 构建。参见[构建指南](https://github.com/MaximusStalsky/RingPocket/blob/main/docs/BUILD.md)、测试和[版本历史](https://github.com/MaximusStalsky/RingPocket/blob/main/CHANGELOG.md)。每个发行版附带 SHA-256 校验值。创意与维护：[MaximusStalsky](https://github.com/MaximusStalsky)。欢迎提交 issue 和 pull request。许可证：[GPL-3.0-only](../LICENSE)，© 2026 MaximusStalsky。
