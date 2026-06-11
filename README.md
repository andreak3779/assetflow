# AssetFlow

> 🚧 **In Development**

An asset management API built with .NET 10, following Clean Architecture and Domain-Driven Design principles.

## Tech Stack

| Layer | Technology |
|---|---|
| ![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white) | Runtime & SDK |
| ![C#](https://img.shields.io/badge/C%23-14.0-239120?logo=csharp&logoColor=white) | Language |
| ![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-Web_API-512BD4?logo=dotnet&logoColor=white) | API host |
| ![xUnit](https://img.shields.io/badge/xUnit-Tests-512BD4?logo=dotnet&logoColor=white) | Test framework |
| ![Moq](https://img.shields.io/badge/Moq-Mocking-8AC149) | Mocking |
| ![FluentAssertions](https://img.shields.io/badge/FluentAssertions-Assertions-5096F0) | Test assertions |
| ![EF Core](https://img.shields.io/badge/EntityFrameworkCore-10.0-512BD4?logo=dotnet&logoColor=white) | ORM (planned) |
| ![SQL Server](https://img.shields.io/badge/SQL_Server-Database-CC2927?logo=microsoftsqlserver&logoColor=white) | Persistence (planned) |

## Project Structure

```
AssetFlow/
├── src/
│   ├── AssetFlow.Domain          # Entities, value objects, domain events
│   ├── AssetFlow.Application     # Use cases, handlers, interfaces
│   ├── AssetFlow.Infrastructure  # EF Core, external services
│   └── AssetFlow.API             # ASP.NET Core Web API
└── tests/
    └── AssetFlow.Tests           # Unit + Integration tests
```

## Branching Strategy

- `main` — protected, production-ready
- `develop` — integration branch
- `feature/phase-N-*` — short-lived feature branches

## License

[MIT](LICENSE)
