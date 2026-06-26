# WoWFontSetter 便携发布说明

## 怎么发给别人

请打包整个 `_dist\WoWFontSetter` 文件夹，而不是只发 `WoWFontSetter.exe`。

目录应保持这样：

```text
WoWFontSetter\
  WoWFontSetter.exe
  fonts\
  assets\
  UI_DESIGN.md
  FONT_SOURCES.md
  PORTABLE_USAGE.md
```

`fonts` 里是随工具附带的简体中文字体，`assets` 里是窗口图片和图标。它们用 exe 相对路径读取，所以文件夹换盘符、换电脑后仍能使用。

## 客户端路径怎么处理

工具启动时按这个顺序找客户端目录：

1. 读取上次保存的 `WoWFontSetter.ini`
2. 如果工具放在 WoW 客户端根目录或子目录，向上查找 `wow.exe`
3. 如果是开发机并且本机旧路径存在，才使用开发兜底路径
4. 找不到时留空，由用户点 `选择...` 指定客户端根目录

用户第一次选择客户端后，工具会自动保存路径到 exe 同目录：

```text
WoWFontSetter.ini
```

为了便携，配置文件不写入 AppData。请把工具放在普通可写目录，不要直接放进 `C:\Program Files` 这类受保护目录。

## 兼容性建议

- 目标系统：Windows 7 及以上，建议 Windows 10/11
- 运行库：使用系统自带或常见的 .NET Framework 4.x
- 字体格式：只选择普通 `.ttf`，不要选 `.ttc` 或 `.otf`
- 应用字体前完全退出 `Wow.exe`
- 如果客户端目录没有 `Fonts` 文件夹，工具会自动创建
- 每次应用都会备份已存在的六个关键字体文件
