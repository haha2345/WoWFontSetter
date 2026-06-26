# WoW 3.3.5 字体设置工具

一个面向 Windows 的小型 WinForms 工具，用来给 World of Warcraft 3.3.5a 客户端快速设置中文字体。

工具只处理客户端 `Fonts` 目录里的 6 个关键字体入口：

- `frizqt__.ttf`
- `arialn.ttf`
- `friends.ttf`
- `morpheus.ttf`
- `skurri.ttf`
- `nim_____.ttf`

每次应用字体前会自动备份已有字体文件，不修改 MPQ，不修改 `Config.wtf`。

## 功能

- 图形界面选择 WoW 3.3.5 客户端目录
- 自动创建 `Fonts` 目录
- 自动备份原有字体
- 自动把选中的 `.ttf` 字体复制并改名为 6 个关键字体入口
- 内置常用简体中文字体预设
- 支持自选普通 `.ttf` 字体
- 客户端路径保存到 exe 同目录的 `WoWFontSetter.ini`

## 使用方法

1. 下载 Release 里的 `WoWFontSetter.zip`。
2. 解压整个文件夹。
3. 运行 `WoWFontSetter.exe`。
4. 选择 WoW 3.3.5 客户端根目录，也就是有 `Wow.exe` 的目录。
5. 选择字体，推荐默认的“霞鹜文楷”。
6. 确保游戏已经完全退出，然后点击“应用”。
7. 重新启动客户端查看效果。

## 发布包结构

```text
WoWFontSetter\
  WoWFontSetter.exe
  使用说明.txt
  assets\
  fonts\
```

`fonts` 和 `assets` 使用 exe 相对路径读取。发布或转发时请保留整个文件夹，不要只复制 exe。

## 构建

在 Windows 上运行：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

构建脚本使用系统 .NET Framework 4.x 自带的 `csc.exe`，输出到：

```text
..\..\_dist\WoWFontSetter\WoWFontSetter.exe
```

## 字体来源

内置字体来源见 [FONT_SOURCES.md](FONT_SOURCES.md)。

## 说明

这是非官方工具，只用于本地客户端字体替换测试。World of Warcraft 相关名称和素材归其权利方所有。
