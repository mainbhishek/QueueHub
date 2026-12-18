# QueueHub

Realtime token / queue management for **restaurants** and **hospitals**.

Customers take a token, watch a live page, and get a **WhatsApp or SMS** when they are next and when it is their turn. Staff run a JWT console to call, recall, skip, and complete tokens. Public display boards update over SignalR.

## Run locally

```powershell
git clone https://github.com/mainbhishek/QueueHub.git
cd QueueHub
dotnet run --project src\QueueHub.Api\QueueHub.Api.csproj --launch-profile http
dotnet run --project src\QueueHub.Web\QueueHub.Web.csproj --launch-profile http
```

- Web: http://localhost:5501
- API / Swagger: http://localhost:5500/swagger

## Demo staff

| Venue | Email | Password |
|---|---|---|
| Spice Garden Restaurant | spice@queue.local | Spice123! |
| CityCare Hospital | citycare@queue.local | Care123! |

## Notifications

By default, messages go to a local outbox (`src/QueueHub.Api/App_Data/notifications`) so the flow works without a paid SMS account. Staff can review the outbox on the console.

To send real WhatsApp / SMS, set Twilio values in `src/QueueHub.Api/appsettings.json`:

```json
"Twilio": {
  "AccountSid": "...",
  "AuthToken": "...",
  "WhatsAppFrom": "whatsapp:+14155238886",
  "SmsFrom": "+1..."
}
```

## Stack

.NET 10 · Clean Architecture · EF Core SQLite · JWT · Blazor Server · SignalR
