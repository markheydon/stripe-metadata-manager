# Tech Stack & Conventions

## Platform

- C# / .NET 10
- Blazor Server (ASP.NET Core)
- Stripe.net 52.x
- xUnit v3, NSubstitute, Playwright (E2E)
- Tailwind CSS v4 standalone CLI

## Architecture

Clean architecture: `Domain` → `Application` → `Infrastructure` → `Web`.

DI registration uses layer extension methods: `AddApplication()`, `AddInfrastructure()`.

## Build quality (Constitution VII)

- `Directory.Build.props` sets `TreatWarningsAsErrors=true` for all projects.
- `dotnet build` and `dotnet test` must complete with **zero warnings**.
- Do not add project-wide `#pragma` or `NoWarn` suppressions without a constitution amendment.
- Narrow, justified suppressions require explicit documentation in the PR or feature spec.

## UI

- HTML + Tailwind only (no Blazor component libraries)
- Chart.js for usage charts; inline SVG icons
