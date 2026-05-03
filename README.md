# 🖨 Barcode Batch Printer
## TSC TDP-225 · TSPL Direct Print · C# .NET 6 WinForms

A lightweight, offline, self-contained desktop application for batch printing
barcode labels to TSC thermal printers from an Excel file.

---

## 📋 Table of Contents
1. [Features](#features)
2. [Requirements](#requirements)
3. [Project Structure](#project-structure)
4. [How to Build](#how-to-build)
5. [How to Publish (Self-Contained)](#how-to-publish)
6. [How to Deploy on Target Machine](#how-to-deploy)
7. [How to Use the App](#how-to-use)
8. [Excel File Format](#excel-format)
9. [TSPL Command Reference](#tspl-reference)
10. [Troubleshooting](#troubleshooting)

---

## Features <a name="features"></a>

- ✅ Upload `.xlsx` Excel file with barcode + quantity columns
- ✅ Validates all rows and highlights errors in red
- ✅ Sends TSPL commands **directly** to TSC printer via Windows RAW spooler
- ✅ No GDI rendering — pure TSPL for maximum speed and accuracy
- ✅ Progress bar during printing
- ✅ Cancel print mid-job
- ✅ Barcode preview (Code128) for selected row
- ✅ Configurable label size, barcode position, speed, darkness
- ✅ Drag-and-drop Excel files onto window
- ✅ Saves settings and last file path between sessions
- ✅ Rolling daily log file in `Logs/` folder
- ✅ **Self-contained** — no .NET runtime needed on target machine

---

## Requirements <a name="requirements"></a>

### Development machine
- Windows 10/11
- [.NET 6 SDK](https://dotnet.microsoft.com/download/dotnet/6.0) or later
- Visual Studio 2022 **or** VS Code with C# extension **or** just the CLI

### Target machine (where you print)
- Windows 7 SP1 or later (Windows 10 recommended)
- TSC TDP-225 printer driver installed
  - Download from: https://www.tscprinters.com/en/product/TDP-225
- No .NET runtime needed (self-contained deployment)

---

## Project Structure <a name="project-structure"></a>

```
BarcodePrinter/
│
├── BarcodePrinter.csproj       # Project file (NuGet packages, target framework)
├── Program.cs                  # Entry point, global error handling
│
├── Models/
│   ├── BarcodeRow.cs           # Data model: barcode + quantity per Excel row
│   └── LabelSettings.cs        # All configurable printer/label parameters
│
├── Helpers/
│   ├── Logger.cs               # Simple daily-rotating log file
│   ├── AppSettings.cs          # JSON persistence of user preferences
│   ├── ExcelReader.cs          # EPPlus-based .xlsx reader + validator
│   ├── TsplBuilder.cs          # Builds TSPL command strings
│   ├── RawPrinter.cs           # Windows API (WritePrinter) for raw output
│   └── BarcodePreview.cs       # ZXing-based Code128 image preview
│
├── Forms/
│   ├── MainForm.cs             # Main window logic
│   ├── MainForm.Designer.cs    # Main window UI layout (code-first)
│   └── LabelSettingsForm.cs    # Settings dialog
│
├── Tools/
│   └── CreateSampleExcel.cs    # Reference code to regenerate sample file
│
├── SampleBarcodes.xlsx         # ← Sample test file
├── settings.json               # Created at runtime — user preferences
└── Logs/
    └── barcode_YYYYMMDD.log    # Created at runtime — rolling log
```

---

## How to Build <a name="how-to-build"></a>

```bash
cd BarcodePrinter

# Restore NuGet packages
dotnet restore

# Build (debug)
dotnet build

# Run directly
dotnet run
```

---

## How to Publish (Self-Contained) <a name="how-to-publish"></a>

This creates a single folder you can copy to any Windows machine — no .NET
runtime installation required.

### For old/32-bit machines (Windows 7+):
```bash
dotnet publish -c Release -r win-x86 --self-contained true \
  -p:PublishSingleFile=false \
  -o publish/win-x86
```

### For modern 64-bit machines:
```bash
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=false \
  -o publish/win-x64
```

### Single-EXE build (larger file, easier to distribute):
```bash
dotnet publish -c Release -r win-x86 --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -o publish/single-exe
```

> **Note:** Single-file builds extract to `%TEMP%` on first run, so startup
> is slower. The folder publish is recommended for old/slow machines.

---

## How to Deploy on Target Machine <a name="how-to-deploy"></a>

1. **Install printer driver** on the target machine first
   - Use the CD that came with the TDP-225, or download from TSC website
   - Verify the printer appears in Control Panel → Devices and Printers

2. **Copy the publish folder** to the target machine (e.g. `C:\BarcodePrinter\`)

3. **Run `BarcodePrinter.exe`** — no installation required

4. On first run, the app creates:
   - `settings.json` — stores your preferences
   - `Logs/` folder — for log files

---

## How to Use the App <a name="how-to-use"></a>

1. **Select Printer** — choose your TSC TDP-225 from the dropdown
   - Click ↺ to refresh the list if your printer was just installed

2. **Upload Excel** — click the button or drag-and-drop an `.xlsx` file
   - The grid shows all rows; invalid rows appear in red

3. **Review data** — click any row to see a barcode preview on the right

4. **Configure label** (optional) — click ⚙ Label Size to adjust dimensions,
   barcode position, speed, and darkness

5. **Click 🖨 PRINT** — confirm the dialog, then watch the progress bar
   - Click ⏹ Cancel to abort mid-job

---

## Excel File Format <a name="excel-format"></a>

| Column A | Column B |
|----------|----------|
| Barcode  | Quantity |
| 1234567890 | 3     |
| PROD-A100  | 5     |

- **Column A**: Any Code128-compatible string (letters, digits, `-`, `_`, spaces)
- **Column B**: Positive integer (how many labels to print)
- Row 1 can be a header row — the app auto-detects and skips it
- Blank rows are silently skipped
- Invalid rows (empty barcode, non-numeric/zero/negative quantity) are
  shown in red and skipped during printing

Use the included `SampleBarcodes.xlsx` as a template.

---

## TSPL Command Reference <a name="tspl-reference"></a>

The app generates TSPL like this for each row:

```
SIZE 60 mm,40 mm        ← Label width × height
GAP 2 mm,0 mm           ← Gap between labels
DIRECTION 1             ← Print direction (0 or 1)
SPEED 2                 ← Print speed (1–4 for TDP-225)
DENSITY 8               ← Darkness (0–15)
CLS                     ← Clear image buffer
BARCODE 50,50,"128",100,2,0,2,2,"1234567890"
PRINT 3,1               ← Print 3 copies
```

The `PRINT qty,1` command handles repetition — the label definition
is sent only once per barcode, making large batches very efficient.

**BARCODE command parameters:**
```
BARCODE X, Y, "type", height, readable, rotation, narrow, wide, "data"
  type     : "128" = Code128
  readable : 0=none, 1=above, 2=below
  rotation : 0=normal
  narrow   : 2 = narrow bar width (dots)
  wide     : 2 = wide bar width multiplier
```

---

## Troubleshooting <a name="troubleshooting"></a>

| Problem | Solution |
|---------|----------|
| No printers in dropdown | Install TSC driver; click ↺ Refresh |
| "Cannot open printer" error | Check printer name matches exactly (case-sensitive in some drivers) |
| Labels print wrong size | Open ⚙ Label Size and match your physical label dimensions |
| Barcode not scanning | Adjust Darkness (try 7–10) and Speed (try 2) |
| App crashes on old PC | Use `win-x86` publish target |
| "Access denied" to printer | Run app as Administrator, or grant print permissions |
| Excel not loading | Ensure file is `.xlsx` (not `.xls`); re-save from Excel |
| Labels feed but don't print | Check DIRECTION setting (try 0 vs 1) |

Check `Logs/barcode_YYYYMMDD.log` for detailed error information.

---

## License

MIT — free for commercial and non-commercial use.

EPPlus is used under its non-commercial license.
For commercial use of EPPlus, purchase a commercial license from Epplus Software.
