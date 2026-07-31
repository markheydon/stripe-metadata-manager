# Development

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Tailwind CSS v4 standalone CLI in `tools/tailwind/` (see `tools/tailwind/README.md`)
- Stripe test-mode restricted key (`rk_test_...`) for live API flows — see [Testing](testing.md)

## First-time setup

```powershell
# Download Tailwind binary (Windows x64 example)
Invoke-WebRequest -Uri "https://github.com/tailwindlabs/tailwindcss/releases/download/v4.0.0/tailwindcss-windows-x64.exe" `
  -OutFile tools/tailwind/tailwindcss.exe

# Build CSS
.\build-css.ps1
```

## Run the app

```powershell
dotnet run --project src/StripeMetadataManager.Web
```

Or with Aspire:

```powershell
dotnet run --project StripeMetadataManager.AppHost
```

Open the URL shown in the console (typically `https://localhost:7xxx`).

## Project layout

```text
src/
  StripeMetadataManager.Domain/
  StripeMetadataManager.Application/
  StripeMetadataManager.Infrastructure/
  StripeMetadataManager.Web/             # Blazor Server host
tests/
  StripeMetadataManager.Domain.Tests/
  StripeMetadataManager.Application.Tests/
  StripeMetadataManager.E2E/
tools/tailwind/
docs/                                    # User-facing guides (this folder)
specs/                                   # Spec Kit feature artifacts
```

## Tailwind CSS

After UI changes, rebuild CSS:

```powershell
.\build-css.ps1
```

Input: `src/StripeMetadataManager.Web/Styles/app.css`  
Output: `src/StripeMetadataManager.Web/wwwroot/css/app.css`

## Quality gates

- Warnings are treated as errors (`Directory.Build.props`).
- Run `dotnet build` and `dotnet test` before opening a PR.
- See [Tech stack](tech-stack.md) for conventions.
