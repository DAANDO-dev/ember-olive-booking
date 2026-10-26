# Ember & Olive — Booking System

Reservation back-end and admin panel for the [Ember & Olive](../websites/restaurant-web) demo restaurant website.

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

## API

| Method | URL | Purpose |
|---|---|---|
| `POST` | `/api/reservations` | Create a booking (validated: name, email, future date, `HH:mm` time, 1–8 guests) |
| `GET` | `/api/reservations?date=2026-12-12` | List bookings (all, or one day) |
| `GET` | `/api/reservations/{id}` | One booking |
| `PATCH` | `/api/reservations/{id}/status` | Set status: `Pending`, `Confirmed` or `Cancelled` |

Try every request from Rider with `src/EmberOlive.Api/EmberOlive.Api.http`.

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

- **No login on the admin page** — anyone who can open it can change bookings. Add authentication before hosting it online.
- The website form does not call the API yet (next step).
- Uses `EnsureCreated()` for the database; switch to EF Core migrations before changing the table in production.
