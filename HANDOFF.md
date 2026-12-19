# HANDOFF — epub-to-pdf 本地接续开发交接文档

> 最后同步时间：2026-12-19  
> 基准提交：`a58c351`（`main`）  
> GitHub 仓库：https://github.com/c30w/epub-to-pdf  
> 关联兄弟项目（EPUB 双端编译器 / DuoPub）：https://github.com/c30w/epub-duokan-pro

本文件汇总了 `epub-to-pdf` 的完整目录结构、演进状态、渲染流水线与本地构建/开发说明，确保在脱离任何云端对话上下文后，可直接于本地无缝接续开发。

---

## 1. 项目定位

基于 **Vivliostyle CLI** 的多看精排 EPUB3 转墨水屏专属 PDF 工具链：

- 内置 8 款 Kindle / Kobo 墨水屏设备的物理尺寸（宽 × 高 mm）、页边距与推荐字号预设（支持单次勾选多设备批量输出）。
- 通过 `duokan-analyzer.mjs` 扫描 EPUB 内真实内嵌字体并白名单保护，将失效的 `res:///` 与多看私有字体名按语义映射到本地 `open-fonts/` 开源字库，支持西文衬线体中英分流。
- 提供 Windows GUI（`DuokanEpubConverter.exe`）、拖拽批处理（`拖入EPUB转PDF.bat`）与 PowerShell CLI（`convert-vivliostyle.ps1`）三种入口。

---

## 2. 完整目录树与文件职责

```text
epub-to-pdf/
├── README.md                              # 用户使用指导、设备预设表与开发说明
├── HANDOFF.md                             # 本文档：本地接续开发交接手册
├── .gitignore                             # 忽略 node_modules、临时 CSS、渲染缓存与测试产物
└── vivliostyle/
    ├── package.json                       # Node.js 依赖：@vivliostyle/cli (^11.6.0), adm-zip (^0.6.1)
    ├── package-lock.json                  # 锁定依赖版本
    ├── DuokanEpubConverter.cs             # Windows WinForms GUI 源码（.NET Framework 4.0，含 8 款设备预设）
    ├── DuokanEpubConverter.exe            # 预编译的 Windows GUI 可执行文件
    ├── duokan-analyzer.mjs                # EPUB 字体分析与动态 CSS 生成器（白名单保护 + 8 槽位映射）
    ├── duokan-theme.json                  # 字体目录与 8 槽位开源字体映射配置
    ├── duokan-semantic.css                # GUI 主流程使用的多看语义兜底与精排保护样式
    ├── convert-vivliostyle.ps1            # PowerShell 批量转换脚本（支持 kpw5 / clara / all）
    ├── 拖入EPUB转PDF.bat                   # Windows 拖拽快速入口（调用 convert-vivliostyle.ps1）
    ├── eink-base.css                      # 静态脚本使用的基础排版保护样式
    ├── eink-fonts.css                     # 静态脚本使用的开源字体映射样式
    ├── eink-override.css                  # 可选强覆盖样式模板
    ├── eink-preserve.css                  # 可选原书精排保护样式模板
    └── open-fonts/                        # 7 款 SIL OFL 1.1 开源中文字体（共 ~74 MB）
        ├── SourceHanSerifCN-Regular.otf   # 槽位：songti / fallbackCJK
        ├── SourceHanSerifCN-Bold.otf      # 槽位：biaosong
        ├── SourceHanSansCN-Medium.otf     # 槽位：heiti
        ├── SourceHanSansCN-Light.otf      # 槽位：xihei
        ├── LXGWWenKai-Regular.ttf         # 槽位：kaiti
        ├── ZhuqueFangsong-Regular.ttf     # 槽位：fangsong
        └── jf-openhuninn-2.1.ttf          # 槽位：yuanti
```

---

## 3. 版本演进与当前状态

| Commit | 日期 | 核心变更摘要 |
| --- | --- | --- |
| `a58c351` | 2026-12-05 | 初始提交：完成 Vivliostyle EPUB 转墨水屏 PDF 工具链、Windows GUI、PowerShell 批量脚本、8 设备预设、`duokan-analyzer.mjs` 字体分析器、SIL OFL 1.1 开源字库与文档 |

> **与兄弟项目 `epub-duokan-pro` 的字重差异提示**：  
> `epub-duokan-pro` 在 `v1.1.0` 已将墨水屏正文字重升级为 `SourceHanSerifCN-Medium.otf`、`LXGWWenKai-Medium.ttf`、`SourceHanSansCN-Regular.otf`；当前 `epub-to-pdf` 仍使用 `Regular` / `Light` 字重（位于 `vivliostyle/open-fonts/` 与 `vivliostyle/duokan-theme.json`）。后续若希望 PDF 墨水屏笔画更厚实清晰，可按需从 `epub-duokan-pro/open-fonts/` 同步字重并更新 `duokan-theme.json` 及 `eink-fonts.css`。

---

## 4. 核心渲染流水线与架构要点

### 4.1 GUI 模式渲染流程（`DuokanEpubConverter.cs`）
1. **字体目录联接**：调用 `EnsureFontsJunction(fontsDir)` 在 `vivliostyle/fonts` 建立 Windows 目录联接（Junction），指向用户选定的字体目录（默认 `./open-fonts`），使相对路径 CSS 在 Vivliostyle 渲染时稳定命中字体。
2. **单书字体分析**：执行 `node duokan-analyzer.mjs <epubPath> <_tmp_fonts_xxx.css>`，扫描 EPUB 内真实内嵌字体与 CSS/XHTML 字体声明，生成该书专属动态字体映射 CSS。
3. **Vivliostyle 出片**：调用 `vivliostyle build`，组合：
   - `--user-style duokan-semantic.css`（多看语义与精排保护）
   - `--style <_tmp_fonts_xxx.css>`（动态字体映射）
   - `--css`（设备物理页面尺寸、页边距与字号）
   - 默认附加 `--proxy-server direct://` 避免本地渲染误走系统代理导致超时（可通过 GUI「允许走代理」关闭）。
4. **临时文件清理**：转换结束或中止后自动删除 `_tmp_fonts_*.css` 与临时渲染缓存。

### 4.2 脚本模式（`convert-vivliostyle.ps1` / `拖入EPUB转PDF.bat`）
- 面向批量自动化场景，默认输出 `KPW5` 与 `ClaraHD` 两个版本，使用 `eink-base.css` + `eink-fonts.css`（支持 `-Device`、`-OutputDir`、`-FontsDir`、`-FontSize`、`-KeepOriginalFontSize`、`-AllowProxy`、`-TimeoutSec`）。

---

## 5. 本地接续开发：环境与构建

### 5.1 克隆与安装依赖
```bash
git clone https://github.com/c30w/epub-to-pdf.git
cd epub-to-pdf/vivliostyle

# 需要 Node.js 18+（首次安装会自动下载 Chromium 渲染内核）
npm ci
```

### 5.2 运行与测试
- **Windows GUI**：直接双击 `vivliostyle\DuokanEpubConverter.exe`。
- **PowerShell CLI**：
  ```powershell
  .\vivliostyle\convert-vivliostyle.ps1 -InputPath "path\to\book.epub" -Device kpw5 -OutputDir ".\tmp_out"
  ```
- **单独测试字体分析器**：
  ```bash
  node vivliostyle/duokan-analyzer.mjs "path/to/book.epub" "./_tmp_fonts_test.css"
  ```

### 5.3 修改设备预设与重编译 Windows GUI
编辑 `vivliostyle/DuokanEpubConverter.cs` 中的 `devices` 列表（`DeviceProfile`）或界面逻辑后，使用 Windows 自带 .NET Framework 4.0 编译器重编译（无需 Visual Studio）：
```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" `
  /utf8output /target:winexe /out:vivliostyle\DuokanEpubConverter.exe `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll `
  vivliostyle\DuokanEpubConverter.cs
```

---

## 6. 提交流程与防踩坑清单

- **切勿提交运行期产物**：提交前请确认未加入 `vivliostyle/node_modules/`、`vivliostyle/fonts`（Junction）、`_tmp_fonts_*.css` 以及测试用的 `.epub` / `.pdf` 文件。
- **修改字体时的联动检查**：更换 `vivliostyle/open-fonts/` 中的字体文件后，需同步检查 `vivliostyle/duokan-theme.json`（GUI 与 `duokan-analyzer.mjs` 使用）以及 `vivliostyle/eink-fonts.css`（PowerShell 静态脚本使用）。
- **隐私与路径规范**：保持所有配置文件使用相对路径，不写入本机用户目录或个人隐私信息。
