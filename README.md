# DataCollectorService

Ten serwis jest częścią systemu, stworzonego przeze mnie do zautomatyzowanego handlu, którego obecnie używam.

## Opis

DataCollectorService to aplikacja .NET Core, która służy do zbierania i przechowywania danych z giełdy Bybit, w tym danych kline (świeczki) i tick (pojedyncze transakcje). Serwis umożliwia również zarządzanie transakcjami i automatyczne aktualizowanie statusów zleceń.

## Funkcjonalności

- **Zbieranie danych kline** - automatyczne pobieranie i zapisywanie danych świeczek z Bybit
- **Zbieranie danych tick** - przechowywanie pojedynczych transakcji
- **Zarządzanie transakcjami** - tworzenie, zamykanie i śledzenie transakcji
- **Automatyczne aktualizacje** - synchronizacja statusów zleceń z Bybit API
- **Integracja z RabbitMQ** - odbieranie danych w czasie rzeczywistym
- **API REST** - udostępnianie danych przez endpointy HTTP

## Technologie

- .NET 8.0
- ASP.NET Core
- Entity Framework Core
- PostgreSQL
- RabbitMQ
- Docker

## Konfiguracja

Aplikacja wymaga skonfigurowania następujących parametrów w `appsettings.json`:

- **Bybit API** - klucze API do komunikacji z giełdą
- **PostgreSQL** - parametry połączenia z bazą danych
- **RabbitMQ** - konfiguracja kolejki wiadomości

## Uruchomienie

```bash
dotnet run
```

Aplikacja będzie dostępna pod adresem `https://localhost:5001` (lub `http://localhost:5000` w trybie HTTP).
