# Ember & Olive — Booking System

Reservation back-end and admin panel for the Ember & Olive demo restaurant website (a separate Next.js site).

**Stack:** .NET 10 · ASP.NET Core Minimal API · EF Core (SQLite) · Blazor Server · OpenAPI / Swagger · xUnit integration tests

```
Website (Next.js)  ──►  EmberOlive.Api (ASP.NET Core + SQLite)  ◄──  EmberOlive.Admin (Blazor)
 guests book a table      saves and serves reservations            owner confirms / cancels
```

## Projects

| Project | What it does |
|---|---|
| `src/EmberOlive.Shared` | Models used by both API and admin (`CreateReservationRequest`, `ReservationDto`, `ReservationStatus`) |
| `src/EmberOlive.Api` | Minimal API on .NET 10. Stores bookings in `bookings.db` (SQLite, created on first start) |
| `src/EmberOlive.Admin` | Blazor Server admin page: bookings per day, confirm / cancel, guest counts |
| `tests/EmberOlive.Api.Tests` | xUnit integration tests: the real API runs in memory against a temporary SQLite file |

## API

| Method | URL | Access | Purpose |
|---|---|---|---|
| `POST` | `/api/reservations` | Public | Create a booking (validated: name, email, future date, `HH:mm` time, 1–8 guests) |
| `GET` | `/api/reservations?date=2026-12-12` | Admin key | List bookings (all, or one day) |
| `GET` | `/api/reservations/{id}` | Admin key | One booking |
| `PATCH` | `/api/reservations/{id}/status` | Admin key | Set status: `Pending`, `Confirmed` or `Cancelled` |

"Admin key" endpoints need the `X-Admin-Key` header, otherwise they answer `401`. Only the Blazor admin
sends it (from the server, never from a browser).

Try the requests from Rider with `src/EmberOlive.Api/EmberOlive.Api.http`, or open **Swagger UI** at
http://localhost:5091/swagger while the API runs in Development (OpenAPI document: `/openapi/v1.json`).

## Tests

```bash
dotnet test
```

16 integration tests (`WebApplicationFactory` + a throw-away SQLite file per run) cover:

- valid booking → `201 Created` with status `Pending`; names trimmed, blank notes stored as `null`
- validation → `400` with field errors: past date, guests outside 1–8, time not `HH:mm`, bad email, too-short name
- admin key → `401` without or with a wrong key, `503` when no key is configured (fails closed)
- admin flow → list one day, confirm a booking, `404` for an unknown id

## Security

| What | Where it lives |
|---|---|
| Owner username + password **hash** (never the password itself) | Admin user-secrets: `Owner:Username`, `Owner:PasswordHash` |
| Shared API key | API user-secrets `AdminApiKey` = Admin user-secrets `BookingApi:AdminKey` |

User-secrets are stored in `%APPDATA%\Microsoft\UserSecrets\`, outside this folder, so they are never committed.
On a real server, set the same values as environment variables (e.g. `Owner__PasswordHash`, `AdminApiKey`).

The admin uses a cookie login (8 hours, HttpOnly, SameSite=Strict), antiforgery tokens on login/logout,
and allows at most 5 login attempts per minute per address.

## First time: set the API key and the owner password

Pick one long random value and give it to both projects:

```bash
dotnet user-secrets set AdminApiKey "<long-random-value>" --project src/EmberOlive.Api
dotnet user-secrets set BookingApi:AdminKey "<long-random-value>" --project src/EmberOlive.Admin
```

Then create the owner login:

```bash
dotnet run --project src/EmberOlive.Admin -- set-owner-password
```

Choose a username (default `owner`) and a password of at least 10 characters. The password is hidden while you type.
Run it again any time to change the password.

## Run it

**In Rider:** open `EmberOlive.Booking.slnx` → run configuration dropdown → *Edit Configurations* → add a **Compound** with `EmberOlive.Api: http` and `EmberOlive.Admin: http` → Run.

**From a terminal** (two windows):

```bash
dotnet run --project src/EmberOlive.Api --launch-profile http
dotnet run --project src/EmberOlive.Admin --launch-profile http
```

- API: http://localhost:5091
- Admin: http://localhost:5116

## Not done yet

- Use **HTTPS** when hosting online (the login cookie must not travel over plain HTTP).
- Each machine or server needs its own API key (see "First time" above).
- Uses `EnsureCreated()` for the database; switch to EF Core migrations before changing the table in production.
