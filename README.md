# epub-to-pdf

基于 **Vivliostyle CLI** 的多看精排 EPUB3 转墨水屏专属 PDF 工具链：按 Kindle / Kobo 各型号物理屏幕尺寸与 300PPI 分辨率精准排版出片，自动分析原书字体声明并映射到本地开源字库，最大程度还原多看精排效果。

## 功能特性

- **多款墨水屏设备原生尺寸预设**：内置 8 款 Kindle / Kobo 常见型号的物理版面尺寸、页边距与推荐字号，支持单次任务同时导出多台设备的 PDF。
- **智能字体分析与语义还原（`duokan-analyzer.mjs`）**：
  - 自动扫描 EPUB 内真实内嵌的字体文件并加入白名单保护，绝不破坏原书自带字体。
  - 自动接管失效的 `res:///` 路径与多看私有字体名（如 `DK-SONGTI`、`DK-KAITI`、`DK-HEITI`、`DK-FANGSONG` 等），按语义归槽到本地开源字库。
  - 支持西文衬线体（如 Times New Roman、Georgia 等）中英分流显示。
- **精排保护样式（`duokan-semantic.css`）**：保留原书背景色、引用底纹、彩色卡片、封面满屏以及防图片/标题孤行溢出。
- **开箱即用的开源字库**：仓库内置 7 款 **SIL Open Font License 1.1** 开源中文字体（位于 `vivliostyle/open-fonts/`）。
- **三种使用方式**：Windows 桌面 GUI（支持拖拽与多设备勾选）、`.bat` 拖拽批处理脚本、PowerShell 命令行。

## 支持的设备预设

| 设备型号 | 输出后缀 | 页面尺寸 (宽 × 高) | 默认页边距 | 默认字号 |
| --- | --- | --- | --- | --- |
| Kindle Paperwhite 5 (6.8" 300PPI) | `KPW5` | `104.65mm × 139.53mm` | `6mm 5.5mm 6mm 5.5mm` | `10pt` |
| Kindle Paperwhite 3/4 (6.0" 300PPI) | `KPW4` | `90.76mm × 122.60mm` | `5mm 4.5mm 5mm 4.5mm` | `9.2pt` |
| Kindle Oasis 2/3 (7.0" 300PPI) | `Oasis` | `107.02mm × 142.24mm` | `6mm 5.5mm 6mm 5.5mm` | `10pt` |
| Kindle Scribe (10.2" 300PPI) | `Scribe` | `157.48mm × 209.97mm` | `10mm 9mm 10mm 9mm` | `11.5pt` |
| Kobo Clara HD / 2E / BW (6.0" 300PPI) | `ClaraHD` | `90.76mm × 122.60mm` | `5mm 4.5mm 5mm 4.5mm` | `9.2pt` |
| Kobo Libra 2 / Colour (7.0" 300PPI) | `Libra` | `107.02mm × 142.24mm` | `6mm 5.5mm 6mm 5.5mm` | `10pt` |
| Kobo Sage / Forma (8.0" 300PPI) | `Sage` | `121.92mm × 162.56mm` | `7mm 6.5mm 7mm 6.5mm` | `10.5pt` |
| Kobo Elipsa / 2E (10.3" 227PPI) | `Elipsa` | `157.10mm × 209.47mm` | `10mm 9mm 10mm 9mm` | `11.5pt` |

## 目录结构

```text
epub-to-pdf/
├── README.md
└── vivliostyle/
    ├── DuokanEpubConverter.exe   # Windows GUI 转换器（.NET Framework 4.0）
    ├── DuokanEpubConverter.cs    # Windows GUI 源码（WinForms）
    ├── duokan-analyzer.mjs       # EPUB 字体分析与动态 CSS 生成器（Node.js）
    ├── duokan-theme.json         # 字体目录与 8 槽位开源字体映射配置
    ├── duokan-semantic.css       # 多看语义兜底与精排保护样式（GUI 主流程使用）
    ├── convert-vivliostyle.ps1   # PowerShell 批量转换脚本
    ├── 拖入EPUB转PDF.bat          # Windows 拖拽快速转换入口（调用 ps1）
    ├── eink-base.css             # 静态脚本使用的基础排版保护样式
    ├── eink-fonts.css            # 静态脚本使用的开源字体映射样式
    ├── eink-override.css         # 可选强覆盖样式模板
    ├── eink-preserve.css         # 可选原书精排保护样式模板
    ├── package.json              # Node.js 依赖清单（@vivliostyle/cli、adm-zip）
    ├── package-lock.json
    └── open-fonts/               # 内置 SIL OFL 1.1 开源中文字体目录
        ├── SourceHanSerifCN-Regular.otf
        ├── SourceHanSerifCN-Bold.otf
        ├── SourceHanSansCN-Medium.otf
        ├── SourceHanSansCN-Light.otf
        ├── LXGWWenKai-Regular.ttf
        ├── ZhuqueFangsong-Regular.ttf
        └── jf-openhuninn-2.1.ttf
```

## 环境要求与安装

1. **Node.js 18+**（需已加入系统 `PATH`）
2. 进入 `vivliostyle` 目录安装依赖（包含 `@vivliostyle/cli` 与 `adm-zip`；首次安装会自动下载 Chromium 渲染内核）：

```bash
cd vivliostyle
npm install
```

> Windows GUI（`DuokanEpubConverter.exe`）仅依赖系统自带的 .NET Framework 4.x，无需额外安装运行库。

## 使用指导

### 方式一：Windows 图形界面（推荐）

1. 完成上述 `npm install` 后，双击运行 `vivliostyle\DuokanEpubConverter.exe`。
2. 将一个或多个 `.epub` 文件（或整个文件夹）直接拖入窗口。
3. 在「2. 适配设备」中勾选需要生成的设备型号（默认勾选 KPW5 与 ClaraHD）。
4. 确认「3. 目录与排版参数」：
   - **字体目录**：默认自动指向同目录下的 `open-fonts`（也可切换为自定义字库目录）。
   - **自定义字号**：留空按设备预设，或填写如 `10.5pt`。
   - **保留原书字号**：勾选后不覆盖 `html { font-size }`。
   - **允许走代理**：默认禁用代理（`--proxy-server direct://`），防止本地渲染超时或走错代理。
5. 点击 **开始转换**，转换完成后自动清理所有临时 CSS 与渲染缓存。

### 方式二：拖拽 `.bat` 快速转换

将 `.epub` 文件或文件夹直接拖到 `vivliostyle\拖入EPUB转PDF.bat` 图标上，自动按默认配置生成 KPW5 与 ClaraHD 两个版本的 PDF。

### 方式三：PowerShell 命令行

```powershell
# 转换单本书为 KPW5 与 ClaraHD 两个版本
.\vivliostyle\convert-vivliostyle.ps1 -InputPath "path\to\book.epub" -Device all

# 批量转换整个目录，仅导出 KPW5，并指定输出目录与自定义字号
.\vivliostyle\convert-vivliostyle.ps1 `
  -InputPath "path\to\epubs" `
  -Device kpw5 `
  -OutputDir "path\to\pdfs" `
  -FontSize "10.5pt"
```

#### `convert-vivliostyle.ps1` 参数说明

| 参数 | 必填 | 默认值 | 说明 |
| --- | :---: | --- | --- |
| `-InputPath` | 是 | — | 单个 `.epub` 文件或包含 `.epub` 的目录 |
| `-Device` | 否 | `all` | 可选 `kpw5`、`clara`、`all` |
| `-OutputDir` | 否 | 源文件同目录 | PDF 输出目录 |
| `-FontsDir` | 否 | `.\vivliostyle\open-fonts` | 字体目录路径 |
| `-FontSize` | 否 | 按设备预设 | 覆盖根字号（如 `10pt`） |
| `-KeepOriginalFontSize` | 否 | 关闭 | 保留原书字号，不注入 `html { font-size }` |
| `-AllowProxy` | 否 | 关闭 | 允许 Vivliostyle 使用系统代理 |
| `-TimeoutSec` | 否 | `1800` | 单本渲染超时时间（秒） |

## 字体主题配置

编辑 `vivliostyle/duokan-theme.json` 可调整字体目录与各语义槽位映射：

```json
{
  "fontsDir": "./open-fonts",
  "license": "100% SIL Open Font License 1.1 (Commercial-Free)",
  "slots": {
    "songti":      "SourceHanSerifCN-Regular.otf",
    "biaosong":    "SourceHanSerifCN-Bold.otf",
    "kaiti":       "LXGWWenKai-Regular.ttf",
    "fangsong":    "ZhuqueFangsong-Regular.ttf",
    "heiti":       "SourceHanSansCN-Medium.otf",
    "xihei":       "SourceHanSansCN-Light.otf",
    "yuanti":      "jf-openhuninn-2.1.ttf",
    "fallbackCJK": "SourceHanSerifCN-Regular.otf"
  }
}
```

## 开发说明

### 渲染流水线（GUI 模式）

1. `DuokanEpubConverter.exe` 调用 `EnsureFontsJunction(fontsDir)` 在 `vivliostyle/fonts` 建立目录联接（Junction），指向当前选定的字体目录。
2. 调用 `node duokan-analyzer.mjs <epubPath> <_tmp_fonts_xxx.css>` 扫描 EPUB 内部 CSS/XHTML，生成本书专属动态字体映射 CSS。
3. 调用 `vivliostyle build` 组合 `--user-style duokan-semantic.css`、`--style <_tmp_fonts_xxx.css>` 以及设备专属 `--css`（页面边距与字号），渲染输出 PDF。
4. 转换完成或中止时自动清理 `_tmp_fonts_*.css` 与临时缓存目录。

### 新增或调整设备预设

编辑 `vivliostyle/DuokanEpubConverter.cs` 中的 `devices` 列表，修改或新增 `DeviceProfile` 后重新编译即可。

### 重新编译 Windows GUI

在 `vivliostyle` 目录下使用 Windows 自带的 .NET Framework 4.0 编译器即可重编译（无需 Visual Studio）：

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" `
  /utf8output /target:winexe /out:vivliostyle\DuokanEpubConverter.exe `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll `
  vivliostyle\DuokanEpubConverter.cs
```

## 内置开源字体许可

`vivliostyle/open-fonts/` 目录下的全部字体均采用 **SIL Open Font License 1.1**：

- **思源宋体 / 思源黑体（Source Han Serif CN / Source Han Sans CN）**：Adobe / Google
- **霞鹜文楷（LXGW WenKai）**：LXGW
- **朱雀仿宋（Zhuque Fangsong）**：TrionesType
- **jf open 粉圆（jf-openhuninn）**：justfont
