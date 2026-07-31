# Tailwind CSS v4 Standalone Binary

Place the Tailwind CSS v4 standalone CLI binary in this directory:

- **Windows**: `tailwindcss.exe` (downloaded from [Tailwind releases](https://github.com/tailwindlabs/tailwindcss/releases))
- **Linux/macOS**: `tailwindcss` binary with execute permissions

Build CSS from the repository root:

```powershell
.\build-css.ps1
```

Or manually:

```powershell
.\tools\tailwind\tailwindcss.exe -i src\StripeMetadataManager.Web\Styles\app.css -o src\StripeMetadataManager.Web\wwwroot\css\app.css
```

The binary is not committed to git in some setups due to size; download the matching platform binary for your OS.
