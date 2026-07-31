# Stripe Metadata Manager

Open-source Blazor Server tool to audit Stripe account metadata usage and safely remove underused keys.

## Features

- Connect with a Stripe **restricted API key** (session-scoped; never persisted to disk)
- Scan 8 object types: Customers, Subscriptions, Products, Prices, Invoices, Payment Intents, Charges, Refunds
- Flag metadata keys used on fewer than **10%** of objects per type
- Review findings with filters, charts, and object ID samples
- Confirm and bulk-delete underused keys with success/failure reporting

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Stripe test-mode restricted key (`rk_test_...`) with read/write on the object types above
- Tailwind CSS v4 standalone CLI (see below)

## Quick start

```powershell
# Clone and enter the repo
git clone https://github.com/markheydon/stripe-metadata-manager.git
cd stripe-metadata-manager

# Download Tailwind binary (Windows x64 example)
# See tools/tailwind/README.md for other platforms
Invoke-WebRequest -Uri "https://github.com/tailwindlabs/tailwindcss/releases/download/v4.0.0/tailwindcss-windows-x64.exe" `
  -OutFile tools/tailwind/tailwindcss.exe

# Build CSS
.\build-css.ps1

# Run the app
dotnet run --project src/StripeMetadataManager.Web
```

Open the URL shown in the console (typically `https://localhost:7xxx`).

## Development

See **[docs/](docs/README.md)** for setup, testing, and conventions.

- [Development guide](docs/development.md) — build, run, Tailwind
- [Testing guide](docs/testing.md) — unit tests, E2E, manual validation
- [Tech stack](docs/tech-stack.md) — architecture and quality gates

Quick local test run:

```powershell
dotnet test
```

Builds and tests treat warnings as errors (`Directory.Build.props`, constitution VII).

## Security

- API keys are held in the server session only, protected with ASP.NET Data Protection
- Keys are not logged or echoed in error messages
- Use [restricted keys](https://docs.stripe.com/keys#limit-access) with minimum permissions

## License

MIT — see [LICENSE](LICENSE).

## Contributing

Contributions welcome. Please open an issue or PR. Feature work should trace to specs in `specs/` per project governance.
