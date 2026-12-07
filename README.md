# Hospital Management System

A REST API for a small hospital, and a web portal that uses it. Patients see their own visits, lab results and bills. Staff see the shift schedule, admins change it, and reception hands out patient access codes.

- **`api/`**: ASP.NET Core on .NET 10 (minimal API, Entity Framework Core, SQLite)
- **`client/`**: Java 21 web app for Tomcat 11 (Jakarta Servlet and JSP, no framework)

First built in 2017 as a college project (ASP.NET Web API 2 with a NetBeans Java client). Rewritten in 2027 on current versions, with sign-in and the security the first version lacked.

| Patient | Staff |
| --- | --- |
| ![Sign in](docs/screenshots/sign-in.png) | ![Shift schedule](docs/screenshots/schedule.png) |
| ![Visits](docs/screenshots/visits.png) | ![New access code](docs/screenshots/access-code.png) |

<details>
<summary>Visit details, and on a phone in dark mode</summary>

![Visit detail](docs/screenshots/visit.png)

![Phone sign in](docs/screenshots/sign-in-phone-dark.png) ![Phone visit](docs/screenshots/visit-phone-dark.png)
</details>

## Try it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download), Java 21 and Maven 3.9.

```sh
# 1. The API, with made-up demo data, on http://localhost:5027
cd api
dotnet run

# 2. In another terminal, the portal on http://127.0.0.1:8080
cd client
HMS_API_URL=http://localhost:5027 mvn -q test-compile exec:exec
```

Demo sign-ins (demo data only, never in production):

| Who | Sign in with |
| --- | --- |
| Patient Asha Verma | patient number `1001`, access code `DEMO-2027` |
| Patient Ravi Shah | patient number `1002`, access code `DEMO-2028` |
| Admin | `admin` / `demo-hms-2027` |
| Reception | `rjoshi` / `demo-hms-2027` |
| Doctor, nurse, lab | `drmehta`, `mpatel`, `squreshi` / `demo-hms-2027` |

In development the API describes itself at http://localhost:5027/openapi/v1.json.

## The API

| Method and path | Who | What |
| --- | --- | --- |
| `POST /api/auth/patient` | anyone | `{patientId, accessCode}` → bearer token |
| `POST /api/auth/staff` | anyone | `{userName, password}` → bearer token |
| `GET /api/patient/me` | patient | Their details |
| `GET /api/patient/visits` | patient | Their stays, newest first, with the billed total |
| `GET /api/patient/visits/{number}` | patient | Treatment, lab results, medicines and bill for one stay |
| `GET /api/staff/me` | staff | Their name and role |
| `GET /api/staff/employees` | staff | Active staff |
| `GET /api/staff/places` | staff | Who is on shifts 1, 2 and 3 at each ward, ICU and theatre |
| `PUT /api/staff/places/{id}/shifts/{shift}` | admin | `{employeeId}`, or `null` to clear |
| `GET /api/staff/patients/{id}` | admin, reception | Check a name before issuing a code |
| `POST /api/staff/patients/{id}/access-code` | admin, reception | A new code, shown once; the old one stops working |
| `GET /health` | anyone | `Healthy` when the database answers |

A patient's number always comes from their token, never from the address, so one patient can't read another's records.

## Running it for real

**API** (`dotnet publish api -c Release`), settings as environment variables:

| Setting | Meaning |
| --- | --- |
| `ConnectionStrings__Hms` | SQLite file, such as `Data Source=/var/lib/hms/hms.db`. Tables are created and upgraded at start. |
| `Hms__KeysPath` | A folder that survives restarts, for the keys that protect sign-in tokens. Without it, a restart signs everyone out. |
| `Hms__TrustedProxies__0` | The address of the web portal or reverse proxy in front, so sign-in limits count per visitor and not per portal. |
| `Hms__TokenMinutes` | How long a sign-in lasts (default 60). |
| `Hms__SignInsPerMinute` | Sign-in attempts allowed per address per minute (default 20). |
| `Hms__SeedDemoData` | `true` loads the demo people above into an empty database. Leave it off in production. |

Serve the API over HTTPS only (behind a reverse proxy is fine). Staff accounts are created in the database for now; passwords are stored as ASP.NET Core Identity hashes.

**Portal**: build with `mvn package` and deploy `client/target/hms-client.war` to Tomcat 11 on Java 21. Set `HMS_API_URL` to the API's address and, if the hospital isn't in India, `HMS_TIME_ZONE` (such as `Europe/London`). Serve it over HTTPS and set `<secure>true</secure>` for the session cookie in `WEB-INF/web.xml`.

## Security

- Patients sign in with their number and a random access code printed on their admission slip. Codes avoid look-alike characters (no 0/O or 1/I/L) and are stored only as hashes.
- Five wrong passwords or codes lock that account or patient number for 15 minutes, and sign-ins are rate limited per address. Unknown numbers lock the same way, so a lock reveals nothing.
- Every API endpoint but sign-in needs a token, and each checks the role it needs. Answers carry `no-store`, `nosniff`, a deny-all Content Security Policy and no framing.
- The portal keeps the API token in the server-side session; the browser only has an HttpOnly, SameSite session cookie, renewed at sign-in. Every form carries a CSRF token, pages send a strict CSP, and nothing from the API is printed unescaped.

## Development

```sh
dotnet test                                   # API: 54 tests against a throwaway SQLite file
cd client && mvn verify                       # portal: 27 tests against a fake API
HMS_E2E_API=http://127.0.0.1:5027 mvn verify  # plus 4 end-to-end tests against a running API
```

CI runs all three on every pull request. After changing the data model, add a migration with `dotnet tool restore && dotnet ef migrations add <Name> --project api -o Data/Migrations`.
