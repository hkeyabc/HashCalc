# HashCalc — 文件/文本哈希校验工具

[English](README.en.md)

绿色免安装的小工具，计算并显示 **文件** 或 **文本** 的 **MD5 / SHA1 / SHA256 / CRC32** 值。
双击 `HashCalc.exe` 即可运行，无需安装任何运行时（基于 Windows 自带的 .NET Framework）。

## 图形界面（双击 HashCalc.exe）

- **文件 File** 页：点“浏览...”选择文件，或把文件拖进窗口，或输入路径后按回车；然后点“计算哈希”。
  双击结果行或右键“复制本行值”即可复制；“复制全部”一键复制所有结果。大文件会显示进度条，可点“取消”中止。
- **文本 Text** 页：输入或粘贴文本，选择编码（UTF-8 / GBK / Unicode / UTF-16 BE / ASCII），点“计算哈希”。

## 多语言（界面语言）

- 界面内置三种语言：**English（默认）**、**简体中文**、**繁體中文**。
- 在窗口底部状态栏的语言下拉框中随时切换，整个界面立即生效，无需重启。
- 自动记住上次使用的语言：优先写入 `HashCalc.exe` 同目录的 `HashCalc.settings`（便携）；若该目录不可写，则回退到 `%APPDATA%\HashCalc\settings.ini`。
- 删除设置文件即可恢复默认英语。

## 图标

- 窗口与文件图标为蓝色 “HK” 徽章；exe 内嵌七种尺寸（16–256），窗口图标使用高分辨率 256 版，放大保持清晰。
- 覆盖 exe 后若资源管理器仍显示旧图标：刷新一次图标缓存（运行 `ie4uinit.exe -show`）或重启资源管理器。

## 命令行

```
HashCalc.exe 文件1 [文件2 ...]           计算一个或多个文件
HashCalc.exe --text "字符串" [-e 编码]    计算文本
HashCalc.exe -                           从标准输入读取文本(UTF-8)
HashCalc.exe --help                      查看帮助
```

编码 `--encoding` 可选：`utf8`（默认）/ `gbk` / `unicode` / `utf16be` / `ascii`

## 目录结构

- `HashCalc.exe`（工作目录根）— 成品，双击即用；
- `HashCalc/` 文件夹 — 源代码与 `build.bat` 构建脚本（使用系统自带编译器，双击即可重新构建），以及图标资产（`icon_src.jpg` 源图、`IconTool.cs` 图标生成工具、`HashCalc.ico` / `icon256.ico` 图标资源）。

## 说明

- CRC32 为标准 IEEE 802.3 反射算法，与 zip/gzip 一致；
- MD5 / SHA1 / SHA256 已通过 Windows `certutil` 交叉验证一致；CRC32 已与 Node `zlib.crc32` 及标准校验向量比对一致；
- 文本按所选编码的字节计算，UTF-8 不含 BOM；
- 适用 Windows 10 x64（系统自带 .NET Framework 4.x 即可，Win10 均已内置）。
