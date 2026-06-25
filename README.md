# Wage Receipt Compressor

SPDX-License-Identifier: Apache-2.0

Windows 11 WinForms app for compressing monthly wage receipt PDFs with Ghostscript and qpdf.

This repository intentionally does not include Ghostscript, qpdf, payroll PDFs, or generated build output. Put third-party tools under the ignored `tools` folder locally, or point the app to installed executables in `appsettings.json`.

## Prerequisites

- Windows 11
- .NET 10 SDK
- Ghostscript for Windows x64
- qpdf for Windows x64, preferably the `msvc64` zip release

## Build

From this directory:

```powershell
dotnet build .\WageReceiptCompressor.csproj
```

## Publish

```powershell
dotnet publish .\WageReceiptCompressor.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

If `tools` exists locally, the publish output keeps it beside `WageReceiptCompressor.exe`.

## Local Tool Setup

The app looks first for:

```text
tools\ghostscript\bin\gswin64c.exe
tools\qpdf\bin\qpdf.exe
```

The `tools` folder is ignored by Git. Use one of these local setup options.

### Option 1: Junctions

This avoids copying large third-party folders into the repo working tree.

```powershell
New-Item -ItemType Directory -Force .\tools | Out-Null
New-Item -ItemType Junction -Path .\tools\ghostscript -Target 'C:\Program Files\gs\gs10.07.1'
New-Item -ItemType Junction -Path .\tools\qpdf -Target 'C:\Tools\qpdf-12.3.2'
```

Adjust the target paths to match your installed/extracted versions. Each target must contain its own `bin` folder.

Verify:

```powershell
.\tools\ghostscript\bin\gswin64c.exe --version
.\tools\qpdf\bin\qpdf.exe --version
```

### Option 2: Copy Tools Locally

```powershell
New-Item -ItemType Directory -Force .\tools | Out-Null
robocopy 'C:\Program Files\gs\gs10.07.1' .\tools\ghostscript /E
robocopy 'C:\Tools\qpdf-12.3.2' .\tools\qpdf /E
```

The copied files remain ignored by Git.

## Optional Tool Overrides

The app checks `tools` first. You can also set explicit executable paths in `appsettings.json` beside the executable or source project:

```json
{
  "GhostscriptPath": "C:\\Path\\To\\gswin64c.exe",
  "QpdfPath": "C:\\Path\\To\\qpdf.exe",
  "Language": "es"
}
```

Supported language values are `es` and `en`. Spanish is the default.

## Privacy and Licensing Notes

- Copyright 2026 Nicolás Guasch.
- This project's source code is licensed under the Apache License 2.0. See `LICENSE`.
- Do not commit wage receipt PDFs.
- Do not commit Ghostscript or qpdf binaries under `tools`.
- Review Ghostscript and qpdf licenses before distributing a packaged app that includes their files.
