# QueueHub

Realtime token / queue management for **restaurants**, **hotels**, and **hospitals**.

Customers scan a counter QR, take a token, watch a live page, and get turn alerts when they are next and when it is their turn. If the page is closed, they can reopen it with the token number and the full mobile number used to join. Public token and board APIs do not return full phone numbers. Staff actions require a signed JWT. Staff run a JWT console to call, recall, skip, and complete tokens. Public display boards show the now-serving number, the next tokens, and a join QR.

Queue events and alerts are fully wired: issuing a token, calling next, skipping, and recalling all write to the customer inbox, staff outbox, and local notification log, and the token page updates live. WhatsApp / SMS delivery to a real phone requires Twilio keys. Without those keys, QueueHub stays in demo mode and does not text the customer.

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
| Harbour Hotel | harbour@queue.local | Hotel123! |

Restaurant and hotel dining counters ask for party size. Each table has a seat count. Staff can add a walk-in, edit party size, seat a chosen table, pause online joining, and mark a table cleaning before it is ready again. Wait quotes use table size and the counter turn time.

Set `PublicWebUrl` on the API and `PublicBaseUrl` on the web app, or `QUEUEHUB_PUBLIC_WEB_URL`, to the public site address before sharing QR codes. A phone cannot open a localhost QR.

WhatsApp and SMS stay in demo mode until Twilio values are set in `appsettings.json` or as `TWILIO_ACCOUNT_SID`, `TWILIO_AUTH_TOKEN`, `TWILIO_WHATSAPP_FROM`, and `TWILIO_SMS_FROM`.

## Notifications

By default, messages go to the customer token inbox, staff outbox, and a local folder (`src/QueueHub.Api/App_Data/notifications`). That is demo mode: the queue events are wired, but a real phone will not receive WhatsApp or SMS until Twilio is configured.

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
