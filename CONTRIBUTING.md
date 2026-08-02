# Contributing

Thank you for contributing to Stripe Metadata Manager.

## Getting started

1. Fork the repository and create a feature branch from `main`
2. Install .NET 10 SDK and download the Tailwind binary (see README)
3. Run `.\build-css.ps1` and `dotnet test` before opening a PR (see [docs/development.md](docs/development.md))

## Code guidelines

- Clean architecture: Domain → Application → Infrastructure → Web
- Business logic stays in Application/Domain; Razor pages call services only
- UI uses HTML + Tailwind only (no Blazor component libraries)
- No secrets in code, logs, or error messages
- Add unit tests for behavior changes in Application layer
- **Warnings as errors**: `Directory.Build.props` sets `TreatWarningsAsErrors`; `dotnet build` and `dotnet test` must complete with zero warnings (constitution VII)

## Spec-driven changes

New features should follow the Spec Kit workflow in `specs/` with traceable requirements and tasks.

## Pull requests

- Describe the spec/task IDs addressed
- Ensure `dotnet test` passes with zero build warnings (warnings are treated as errors)
- Update README or quickstart if behavior or setup changes
