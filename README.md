# ofertownia-applications

Usługa aplikacji Ofertowni. Przechowuje aplikacje kandydatów na ogłoszenia, historię zmian etapów
i wyświetlenia formularza aplikacji.

- Kandydat składa aplikację na opublikowane ogłoszenie: źródło (`list`, `search` albo `direct`),
  list motywacyjny (najwyżej 4000 znaków) i zgoda na udział w rekrutacji. Usługa sprawdza ogłoszenie
  w usłudze ogłoszeń i zapisuje przy aplikacji pracodawcę, do którego ogłoszenie należy. Nowa aplikacja
  ma etap `new`. Po zapisie usługa wysyła zdarzenie `ApplicationSubmitted`.
- Pracodawca widzi aplikacje na swoje ogłoszenia razem z podsumowaniem kandydata z usługi kandydatów
  (jedno wywołanie dla całej listy), otwiera szczegóły aplikacji, ocenia ją od 1 do 5 i zmienia etap:
  `new`, `in_review`, `interview`, `offer`, `hired`, `rejected`.
- Zmiana etapu trafia do historii (`stage_changes`) i wysyła zdarzenie `ApplicationStageChanged`.
  Ustawienie etapu takiego samego jak obecny niczego nie zapisuje i nie wysyła zdarzenia.
- Formularz aplikacji zapisuje swoje wyświetlenia razem ze źródłem.

Stos: .NET 10, ASP.NET Core (minimal API), PostgreSQL (Dapper, FluentMigrator),
RabbitMQ (MassTransit 8).

## Endpointy

| Metoda | Ścieżka | Opis |
|---|---|---|
| GET | `/health` | Stan usługi: 200, gdy baza odpowiada, 503 w przeciwnym razie |
| POST | `/offers/{offerId}/form-views` | Zapis wyświetlenia formularza aplikacji, `source`: `list`, `search` albo `direct` |
| POST | `/applications` | Złożenie aplikacji na opublikowane ogłoszenie |
| GET | `/candidate/applications` | Aplikacje kandydata z nagłówka, od najnowszej |
| GET | `/employer/offers/{offerId}/applications?stage=` | Aplikacje na ogłoszenie pracodawcy z podsumowaniem kandydata, od najnowszej |
| GET | `/employer/applications/{id}` | Szczegóły aplikacji: kandydat, list motywacyjny, ocena, historia etapów |
| POST | `/employer/applications/{id}/viewed` | Oznaczenie aplikacji jako otwartej (zapisuje czas pierwszego otwarcia) |
| PUT | `/employer/applications/{id}/stage` | Zmiana etapu aplikacji |
| PUT | `/employer/applications/{id}/rating` | Ocena aplikacji od 1 do 5 |
| POST | `/employer/applications/{id}/notes` | Dodanie wewnętrznej notatki firmy do aplikacji |
| GET | `/employer/applications/{id}/notes` | Notatki firmy przy aplikacji, od najnowszej |

Endpointy kandydata (`/applications`, `/candidate/...`) wymagają nagłówka `X-Demo-Candidate-Id`,
a endpointy `/employer/...` nagłówków `X-Demo-Employer-Id` i `X-Demo-User-Id` (bez prawdziwego
logowania, nagłówki ustawia warstwa serwerowa aplikacji webowej). Zapis wyświetlenia formularza działa
także bez nagłówka kandydata. Ogłoszenie albo aplikacja innego pracodawcy zwraca 404, tak samo jak
nieistniejące. Błędy mają format `application/problem+json` z polskim tytułem.
Szczegóły: `contracts/provided/openapi.yaml`.

## Struktura

| Katalog | Zawartość |
|---|---|
| `src/Ofertownia.Applications.Api` | host, `Program.cs`, `Endpoints/` (mapowanie tras), `Handlers/` (logika endpointów) |
| `src/Ofertownia.Applications` | walidacja i reguły aplikacji, repozytoria (Dapper), klienci usług ogłoszeń i kandydatów, ładowanie danych demo |
| `src/Ofertownia.Applications.Database` | migracje FluentMigrator (`Migrations/`) |
| `src/Ofertownia.Applications.Contracts` | DTO żądań i odpowiedzi, zdarzenia (`Events/`, przestrzeń nazw `Ofertownia.Events`) |
| `tests/Ofertownia.Applications.UnitTests` | testy czystej logiki (NUnit) |
| `tests/Ofertownia.Applications.ApiTests` | testy API: `WebApplicationFactory` + Postgres w Testcontainers, atrapy usług ogłoszeń i kandydatów |
| `seed/applications-seed.json` | dane demo (kopia z `ofertownia-platform`, nie edytujemy ręcznie) |

## Testy

```bash
dotnet test
```

Testy API uruchamiają Postgresa w kontenerze (Testcontainers), więc Docker musi działać. Cały stos
(`compose`) nie jest potrzebny: usługi ogłoszeń i kandydatów zastępują atrapy HTTP
(`FakeOffersApi`, `FakeCandidatesApi`), RabbitMQ harness testowy MassTransit, a czas
`FakeTimeProvider`. Szybki test dymny jednego endpointu:

```bash
dotnet test --filter Category=Smoke
```

Obraz Postgresa w testach można zmienić zmienną `OFERTOWNIA_TEST_POSTGRES_IMAGE`
(domyślnie `postgres:17-alpine`).

## Uruchomienie lokalne

Potrzebny jest Postgres z bazą `applications` (np. ze stosu z `ofertownia-platform`).

```bash
cp .env.example .env   # uzupełnij hasło
set -a; source .env; set +a
dotnet run --project src/Ofertownia.Applications.Api
```

Wartość `ConnectionStrings__Database` w `.env` musi być w apostrofach, bo zawiera `;`, a bez nich
`source` potnie ją na osobne polecenia.

Usługa słucha na `http://localhost:5102`. Migracje uruchamiają się przy starcie. Dane demo ładują się
tylko do pustej bazy i tylko po włączeniu:

```bash
Seed__Enabled=true Seed__DataDay=$(date -u +%F) dotnet run --project src/Ofertownia.Applications.Api
```

Składanie aplikacji i lista aplikacji ogłoszenia pytają usługę ogłoszeń (`Services__Offers`,
lokalnie `http://localhost:5101`), a lista i szczegóły aplikacji usługę kandydatów
(`Services__Candidates`, lokalnie `http://localhost:5103`). Zdarzenia wymagają RabbitMQ
(`RabbitMq__Host`, `RabbitMq__Username`, `RabbitMq__Password`). Bez brokera usługa startuje,
a `/health` zwraca 200, ale złożenie aplikacji i zmiana etapu czekają, aż MassTransit połączy się
z brokerem.

## Konfiguracja

| Klucz (zmienna środowiskowa) | Znaczenie | Domyślnie |
|---|---|---|
| `ConnectionStrings__Database` | połączenie z Postgresem (Npgsql) | brak, wymagane |
| `Services__Offers` | adres usługi ogłoszeń | brak, wymagane (w `Development`: `http://localhost:5101`) |
| `Services__Candidates` | adres usługi kandydatów | brak, wymagane (w `Development`: `http://localhost:5103`) |
| `RabbitMq__Host`, `RabbitMq__Username`, `RabbitMq__Password` | broker | `localhost`, `guest`, `guest` |
| `Seed__Enabled` | ładowanie danych demo do pustej bazy przy starcie | `false` |
| `Seed__DataDay` | dzień D (`yyyy-MM-dd`), względem którego liczone są daty w danych demo | brak, wymagane przy `Seed__Enabled=true` |
| `Seed__Path` | katalog z `applications-seed.json` względem katalogu aplikacji | `seed` |
| `ASPNETCORE_HTTP_PORTS` | port HTTP w kontenerze | `8080` |

## Obraz Dockera

```bash
docker build -t ofertownia-applications:local .
```

Obraz działa na `mcr.microsoft.com/dotnet/aspnet:10.0-alpine` jako użytkownik `app`, słucha na
porcie 8080 i zawiera katalog `seed/`. Workflow `.github/workflows/images.yml` buduje obraz dla
`linux/amd64` i `linux/arm64` i publikuje go w `ghcr.io/hculap/ofertownia-applications`.

## Kontrakty

- `contracts/provided/openapi.yaml`: HTTP API tej usługi (OpenAPI 3.1).
- `contracts/provided/events.yaml`: zdarzenia `ApplicationSubmitted` i `ApplicationStageChanged`
  (JSON Schema) z opisem nazw w RabbitMQ i MassTransit.
- `contracts/provided/statistics.yaml`: kontrakt statystyk ogłoszenia uzgodniony z zespołem panelu
  pracodawcy.
- `contracts/consumed/offers/openapi.yaml`: kopia kontraktu usługi ogłoszeń
  (używamy `GET /internal/offers/{id}`).
- `contracts/consumed/candidates/openapi.yaml`: kopia kontraktu usługi kandydatów
  (używamy `GET /internal/candidates/{id}/summary` i `POST /internal/candidates/summaries`).

Mapa usług, zdarzeń i portów: repozytorium `ofertownia-platform`.
