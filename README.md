# Boilerplate API

Vorlage für eine SIMON AI LABS Produkt-API (ASP.NET Core, .NET 10), abgeleitet aus
`filing-service-api`, `invoice-service-api`, `minimum-tax-api` und `platform-service-api`. Sie
bringt alles mit, was dort jede API hat, plus einen kleinen Beispiel-Slice (Umsatzsteuer-Rechner),
den man durch die eigene Fachlogik ersetzt. Regeln für Code und Agenten stehen in
[AGENTS.md](AGENTS.md).

| Baustein | Umsetzung |
|---|---|
| REST | Controller unter `/v1`, `ProblemDetails` aus einer zentralen `GlobalExceptionMiddleware` |
| API-Key-Auth | `X-API-Key` über das gemeinsame Paket `SimonAiLabs.Platform.Access` gegen `platform-service-api` (Tenant, Limits, Usage-Metering) |
| MCP | Streamable HTTP unter `/mcp` (zustandslos), Tools rufen dieselben Services wie die Controller |
| Doku | OpenAPI unter `/openapi/v1.json`, Scalar unter `/docs`, mit `X-API-Key`-Feld |
| Health | `/health/live`, `/health/ready` |
| Tests | Unit, Integration (`WebApplicationFactory`), End-to-End (echter Kestrel-Port + MCP-Client-SDK), Architektur (Roslyn) |
| Qualität | Warnings als Fehler, Analyzer, NuGet-Audit, Lock-Files, Coverage-Gate ≥ 90 % (Fehlergrenzen 100 %) |
| Betrieb | `Dockerfile` (non-root, Digest-gepinnt), GitHub-Actions-CI, `server.json` für die MCP Registry |

## Schnellstart

Voraussetzungen: .NET SDK 10.0.400+ und ein GitHub-Token mit `read:packages` für den Feed der
Organisation (das Auth-Paket liegt nur dort).

```bash
export GITHUB_PACKAGES_USER=<github-user>
export GITHUB_PACKAGES_TOKEN=<token-mit-read:packages>
```

Neue API aus der Vorlage erzeugen (ersetzt `Boilerplate`/`boilerplate` überall, auch in
Projektnamen, Namespaces und dem Produktcode `boilerplate-api`):

```bash
dotnet new install .
```

```bash
dotnet new saie-api -n Payroll -o ../payroll-service-api
```

Starten:

```bash
dotnet run --project src/Boilerplate.Api
```

Dann `http://localhost:5080/docs` öffnen. In `Development` sind API-Keys aus
(`appsettings.Development.json`), alles ist ohne Plattform sofort aufrufbar:

```bash
curl -s -X POST http://localhost:5080/v1/vat/calculations -H 'content-type: application/json' -d '{"netAmount":100,"ratePercent":19}'
```

Den MCP-Endpunkt in Claude Code einbinden:

```bash
claude mcp add --transport http boilerplate http://localhost:5080/mcp
```

## Öffentlicher Vertrag

| Route | Zweck | Key |
|---|---|---|
| `GET /v1/vat/rates` | unterstützte Steuersätze | ja |
| `POST /v1/vat/calculations` | USt und Brutto aus Netto und Satz | ja |
| `POST /mcp` | MCP-Tools `list_vat_rates`, `calculate_vat` | ja |
| `GET /openapi/v1.json`, `GET /docs` | Vertrag und Scalar-Referenz | nein |
| `GET /health/live`, `GET /health/ready` | Probes | nein |
| `GET /` | Weiterleitung auf `/docs` | nein |

Fehler sind immer `application/problem+json` mit `type`, `title`, `status`, `detail`, `instance`
und `traceId`:

| Status | `type` (`urn:boilerplate:problem:…`) | Wiederholen |
|---|---|---|
| 400 | `request-rejected` (mit `errors`), `malformed-json`, Modellvalidierung | nein, Anfrage korrigieren |
| 401 | `api-key-rejected` | nein, gültigen Key senden |
| 403 | `api-key-scope-insufficient` | nein |
| 429 | `rate-limit-exceeded`, `concurrency-limit-exceeded` | ja, nach `Retry-After` |
| 503 | `api-key-check-unavailable` | ja, nach `Retry-After` |
| 500 | `unexpected-error` | ja, mit Backoff |

Ein MCP-Tool, das eine Fachregel verletzt, antwortet mit `isError: true` und derselben Meldung wie
REST; fehlgeschlagene Tool-Aufrufe werden nicht als Usage gezählt.

## API-Keys

Ausgeliefert ist `PlatformAccess:Enabled=true`: ohne `PlatformAccess:InternalKey` startet der
Dienst nicht, statt offen zu laufen. Die Keys (`saie_live_...`) verwalten Kunden im Kundenportal;
die Plattform kennt den Dienst unter seinem `ProductCode`. Geschützt sind `/v1` und `/mcp`.

| Schlüssel | Default | Hinweis |
|---|---|---|
| `PlatformAccess:Enabled` | `true` (`false` in Development) | |
| `PlatformAccess:PlatformBaseUrl` | `https://platform-service-api.simon-ai-enterprise.de` | |
| `PlatformAccess:InternalKey` | — | Secret, nur als Umgebungsvariable `PlatformAccess__InternalKey` |
| `PlatformAccess:ProductCode` | `boilerplate-api` | muss auf der Plattform als Produkt existieren |
| `PlatformAccess:ProtectedPaths` | `["/v1", "/mcp"]` | |
| `PlatformAccess:RequestsPerMinute`, `MaxConcurrentRequests` | `0` (aus) | je Tenant und Instanz |

Alle weiteren Schlüssel und die Marketplace-Weiterleitungen beschreibt die README des Pakets in
`platform-service-api/Packages/SimonAiLabs.Platform.Access`.

## Build, Tests und CI

```bash
dotnet build Boilerplate.slnx
```

```bash
dotnet test Boilerplate.slnx
```

| Suite | Prüft |
|---|---|
| `Boilerplate.Api.ArchitectureTests` | Ordner, ein Typ pro Datei, kein `try` außerhalb der Fehlergrenzen, Controller nur gegen Interfaces, keine `using` außerhalb `GlobalUsings.cs`, jede Route integrationsgetestet |
| `Boilerplate.Api.UnitTests` | Services, Controller, MCP-Tools, Middleware ohne HTTP-Server |
| `Boilerplate.Api.IntegrationTests` | jede Route über `WebApplicationFactory<Program>`, Key-Prüfung, Usage, OpenAPI, Scalar, MCP JSON-RPC |
| `Boilerplate.Api.EndToEndTests` | echter Kestrel-Port, `HttpClient` über TCP und das offizielle MCP-Client-SDK, Keys an |

Die Plattform ersetzt in den Tests nur `FakePlatform` am HTTP-Handler des Paket-Clients; Paket,
Cache, Limiter und Usage-Report laufen echt. Coverage lokal wie in CI:

```bash
dotnet test Boilerplate.slnx --settings coverage.runsettings --collect "XPlat Code Coverage" --results-directory TestResults
```

```bash
python3 scripts/coverage-gate.py TestResults 90 Middleware/GlobalExceptionMiddleware.cs Middleware/McpToolErrorFilter.cs
```

`.github/workflows/ci.yml` baut, führt die vier Suites und das Coverage-Gate aus, baut das Image
und macht einen Smoke-Test. In CI gilt `CI=true`: Restore gegen die Lock-Files, NuGet-Audit als
Fehler. Nach einer Paketänderung die Lock-Files lokal mit `dotnet restore` erneuern und mit
committen.

## Container

```bash
docker build --secret id=github_packages_token,env=GITHUB_PACKAGES_TOKEN -t boilerplate-api .
```

```bash
docker run --rm -p 8080:8080 -e PlatformAccess__InternalKey=<secret> boilerplate-api
```

Mit `--target test` laufen alle Suites im Image. Das Image läuft als non-root auf Port 8080 und
passt so direkt auf Cloud Run (`europe-west1`, wie die anderen Dienste).

## Einen eigenen Slice hinzufügen

1. `Dtos/<Name>Request.cs`, `Dtos/<Name>Response.cs` mit XML-Kommentaren (werden zu OpenAPI/Scalar).
2. `Interfaces/I<Name>Service.cs` und `Services/<Name>Service.cs`; Fachfehler als Ableitung von
   `BoilerplateException` in `Domain/Exceptions/`.
3. Eine Zeile in `BoilerplateServiceCollectionExtensions`: `services.AddSingleton<I<Name>Service, <Name>Service>();`
4. `Controllers/<Name>Controller.cs` (dünn) und, wenn die Operation als MCP-Tool angeboten werden
   soll, eine Methode in `BoilerplateMcpTools` (oder eine eigene Tool-Klasse in `.WithTools([...])`).
5. Tests: `<Name>ServiceTests` und `<Name>ControllerTests` (Unit), Aufruf jeder Route in
   `IntegrationTests`, bei kundenrelevanten Abläufen ein Schritt in `CustomerJourneyTests`.
6. Den Beispiel-Slice `Vat*` löschen, sobald der eigene steht.

Vor dem ersten Deployment: `ProductCode` auf der Plattform anlegen, `server.json` (Name, URL,
Version) anpassen und diese README auf den echten Dienst umschreiben.

## Offene Punkte

- Keine.
