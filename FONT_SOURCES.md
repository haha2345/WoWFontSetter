# Font Sources

这些字体作为独立文件放在 `fonts` 目录，不嵌入 exe。工具只引用它们的路径。

## 已准备字体

| UI 名称 | 文件名 | 来源 | 说明 |
| --- | --- | --- | --- |
| 霞鹜文楷（简体楷体，推荐） | `LXGWWenKai-Regular.ttf` | `https://github.com/lxgw/LxgwWenKai` | 开源中文楷体，项目使用 OFL 1.1 |
| 思源宋体 CN（简体宋体） | `SourceHanSerifCN-Regular.ttf` | `https://github.com/junmer/source-han-serif-ttf` | 静态 TTF，简体中文正文覆盖完整，项目使用 OFL 1.1 |
| 得意黑（简体标题黑体） | `SmileySans-Oblique.ttf` | `https://github.com/atelier-anchor/smiley-sans` | 静态 TTF，适合标题风格，项目使用 OFL 1.1 |

## 下载地址

- `LXGWWenKai-Regular.ttf`
  - `https://raw.githubusercontent.com/lxgw/LxgwWenKai/main/fonts/TTF/LXGWWenKai-Regular.ttf`
- `SourceHanSerifCN-Regular.ttf`
  - `https://raw.githubusercontent.com/junmer/source-han-serif-ttf/master/SubsetTTF/CN/SourceHanSerifCN-Regular.ttf`
- `SmileySans-Oblique.ttf`
  - `https://github.com/atelier-anchor/smiley-sans/releases/download/v2.0.1/smiley-sans-v2.0.1.zip`

## 选择原则

- 只准备可以公开分发的开源字体。
- 不把 Windows 自带字体复制进发布包；`系统等线` 只作为本机存在时的可选项。
- 优先静态 `.ttf`。变量字体不再作为默认预设，减少 WinForms 预览和 WoW 3.3.5 老客户端兼容风险。
