# HashCalc — File/Text Hash Tool

[简体中文](README.md)

A small portable tool that computes and displays **MD5 / SHA1 / SHA256 / CRC32** for **files** or **text**.
Just double-click `HashCalc.exe` — no installation or runtime setup required (built on the .NET Framework that ships with Windows).

## GUI (double-click HashCalc.exe)

- **File** tab: click "Browse..." to pick a file, drag & drop a file into the window, or type a path and press Enter; then click "Compute".
  Double-click a result row or right-click "Copy row value" to copy it; "Copy All" copies every result in one click. Large files show a progress bar, and "Cancel" aborts the run.
- **Text** tab: type or paste text, choose an encoding (UTF-8 / GBK / Unicode / UTF-16 BE / ASCII), and click "Compute".

## UI language

- Three languages built in: **English** (default), **Simplified Chinese**, **Traditional Chinese**.
- Switch anytime from the language drop-down in the status bar; the whole UI updates immediately, no restart needed.
- The last language is remembered: written to `HashCalc.settings` next to `HashCalc.exe` (portable) when that folder is writable, otherwise to `%APPDATA%\HashCalc\settings.ini`.
- Delete the settings file to fall back to English.

## Icon

- Window and file icons are the blue "HK" badge; the exe embeds seven sizes (16–256 px) and the window icon uses the high-resolution 256 px image, so it stays crisp when scaled up.
- If Explorer still shows an old icon after overwriting the exe: refresh the icon cache once (run `ie4uinit.exe -show`) or restart Explorer.

## Command line

```
HashCalc.exe file1 [file2 ...]            hash one or more files
HashCalc.exe --text "string" [-e enc]     hash text
HashCalc.exe -                            read text from stdin (UTF-8)
HashCalc.exe --help                       show help
```

`--encoding` choices: `utf8` (default) / `gbk` / `unicode` / `utf16be` / `ascii`

## Directory layout

- `HashCalc.exe` (workspace root) — the finished program, double-click to run;
- `HashCalc/` — source code and the `build.bat` build script (uses the built-in Windows compiler, double-click to rebuild), plus icon assets (`icon_src.jpg` source image, `IconTool.cs` icon generator, `HashCalc.ico` / `icon256.ico` icon resources).

## Notes

- CRC32 is the standard IEEE 802.3 reflected algorithm, consistent with zip/gzip;
- MD5 / SHA1 / SHA256 cross-verified against Windows `certutil`; CRC32 verified against Node `zlib.crc32` and standard test vectors;
- Text is hashed as the bytes of the chosen encoding; UTF-8 without BOM;
- Requires Windows 10 x64 (the built-in .NET Framework 4.x is enough; every Windows 10 install has it).
