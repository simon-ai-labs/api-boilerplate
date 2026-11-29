# Boilerplate API

Vorlage für eine SIMON AI LABS Produkt-API (ASP.NET Core, .NET 10), abgeleitet aus
`filing-service-api`, `invoice-service-api`, `minimum-tax-api` und `platform-service-api`. Sie
bringt alles mit, was dort jede API hat, plus einen kleinen Beispiel-Slice (Umsatzsteuer-Rechner),
den man durch die eigene Fachlogik ersetzt. Regeln für Code und Agenten stehen in
[AGENTS.md](AGENTS.md).

| Baustein | Umsetzung |
|---|---|
| REST | Controller unter `/v1`, `ProblemDetails` aus einer zentralen `GlobalExceptionMiddleware` |
| API-Key-Auth | NuGet-Paket `SimonAiLabs.Platform.Access` voll eingebunden: `X-API-Key` gegen `platform-service-api`, Tenant im Code, Grants für REST und MCP, Limits je Tenant, Usage-Abrechnung, Marketplace-Weiterleitung |
| MCP | Streamable HTTP unter `/mcp` (zustandslos), Tools rufen dieselben Services wie die Controller |
| Doku | OpenAPI unter `/openapi/v1.json`, Scalar unter `/docs`, mit `X-API-Key`-Feld |
| Health | `/health/live`, `/health/ready` |
| Tests | Unit, Integration (`WebApplicationFactory`), End-to-End (echter Kestrel-Port + MCP-Client-SDK), Architektur (Roslyn) |
| Qualität | Warnings als Fehler, Analyzer, NuGet-Audit, Lock-Files, Coverage-Gate ≥ 90 % (Fehlergrenzen 100 %) |
| Security | SAST (Semgrep), SCA (Trivy: NuGet-Graph, Lizenzen, Image), DAST (OWASP ZAP gegen das laufende Image) |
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
| `GET /v1/access` | der aufrufende Key: Tenant, Offer, Kontingent, Grants (nicht abgerechnet) | ja |
| `GET /v1/vat/rates` | unterstützte Steuersätze | ja, Grant `vat` |
| `POST /v1/vat/calculations` | USt und Brutto aus Netto und Satz | ja, Grant `vat` |
| `POST /mcp` | MCP-Tools `list_vat_rates`, `calculate_vat` | ja, Tools mit Grant `vat` |
| `GET /openapi/v1.json`, `GET /docs` | Vertrag und Scalar-Referenz | nein |
| `GET /health/live`, `GET /health/ready` | Probes | nein |
| `GET /` | Weiterleitung auf `/docs` | nein |

Fehler sind immer `application/problem+json` mit `type`, `title`, `status`, `detail`, `instance`
und `traceId`:

| Status | `type` (`urn:boilerplate:problem:…`) | Wiederholen |
|---|---|---|
| 400 | `request-rejected` (mit `errors`), `malformed-json`, Modellvalidierung | nein, Anfrage korrigieren |
| 401 | `api-key-rejected` | nein, gültigen Key senden |
| 403 | `api-key-scope-insufficient` (Key ohne Grant) | nein, Key mit passendem Plan verwenden |
| 429 | `rate-limit-exceeded`, `concurrency-limit-exceeded` | ja, nach `Retry-After` |
| 503 | `api-key-check-unavailable` | ja, nach `Retry-After` |
| 500 | `unexpected-error` | ja, mit Backoff |

Ein MCP-Tool, das eine Fachregel verletzt, antwortet mit `isError: true` und derselben Meldung wie
REST; fehlgeschlagene Tool-Aufrufe werden nicht als Usage gezählt.

## SimonAiLabs.Platform.Access

Die Authentifizierung kommt vollständig aus dem gemeinsamen NuGet-Paket aus
`platform-service-api/Packages/SimonAiLabs.Platform.Access`; der Dienst hat keinen eigenen
Auth-Code und speichert keine Keys.

| Teil | Wo | Was |
|---|---|---|
| Feed | `nuget.config` | `SimonAiLabs.*` kommt nur aus `https://nuget.pkg.github.com/simon-ai-labs`, alles andere nur von nuget.org. Token aus `GITHUB_PACKAGES_USER`/`GITHUB_PACKAGES_TOKEN`, in CI der `GITHUB_TOKEN`, im Docker-Build ein Build-Secret. |
| Version | `Directory.Packages.props` | `SimonAiLabs.Platform.Access` zentral gepinnt, per Hash in den Lock-Files. |
| Registrierung | `BoilerplateServiceCollectionExtensions` | `AddPlatformAccess(configuration)` plus der eigene `BoilerplateUsageClassifier`. |
| Pipeline | `BoilerplateApplicationExtensions` | `GlobalExceptionMiddleware` → `UseRouting` → `UsePlatformAccess` → `UsePlatformGrants` → Endpunkte → `MapPlatformMarketplace`. |
| Fehler | `GlobalExceptionMiddleware`, `McpToolErrorFilter` | `PlatformAccessException` wird zu 401/403/429/503 mit `Retry-After`, auf MCP zu einem Tool-Fehler. |
| Tenant | `AccessController` | `HttpContext.GetPlatformAccess()` liefert Tenant, Produkt, Offer, Kontingent, Laufzeit und Grants. |
| Grants | `BoilerplateGrants`, `[RequirePlatformGrant]` | REST prüft das Paket selbst. Für MCP, wo alle Tools denselben Endpunkt teilen, blendet `McpPlatformAccessFilter` Tools ohne Grant in `tools/list` aus und lehnt ihren Aufruf ab. |
| Abrechnung | `BoilerplateUsageClassifier` | REST zählt unter dem `[EndpointName]` (`CalculateVat`), `GetAccess` ist frei; auf `/mcp` zählt nur ein erfolgreicher Tool-Aufruf als `mcp-tool-call`. Gemeldet wird gebündelt an `POST /v1/internal/access/usage`. |
| Tests | `tests/TestInfrastructure/FakePlatform.cs` | ersetzt nur den HTTP-Handler des Paket-Clients; Introspection, Cache, Grants, Limiter und Usage-Report laufen echt. Keys: `saie_live_valid` (Grant `vat`), `saie_live_ungranted`, `saie_live_revoked`. |

Ausgeliefert ist `PlatformAccess:Enabled=true`: ohne `PlatformAccess:InternalKey` startet der
Dienst nicht, statt offen zu laufen. Kunden verwalten ihre Keys (`saie_live_...`) im Kundenportal.

| Schlüssel | Default | Hinweis |
|---|---|---|
| `PlatformAccess:Enabled` | `true` (`false` in Development) | ohne Keys werden auch keine Grants geprüft; ein mitgesendeter Key wird dann mit 401 abgelehnt |
| `PlatformAccess:PlatformBaseUrl` | `https://platform-service-api.simon-ai-enterprise.de` | |
| `PlatformAccess:InternalKey` | — | Secret, nur als Umgebungsvariable `PlatformAccess__InternalKey` |
| `PlatformAccess:ProductCode` | `boilerplate-api` | muss auf der Plattform als Produkt existieren |
| `PlatformAccess:ProtectedPaths` | `["/v1", "/mcp"]` | |
| `PlatformAccess:RequestsPerMinute`, `MaxConcurrentRequests` | `0` (aus) | je Tenant und Instanz, sonst 429 |
| `PlatformAccess:Marketplace:Enabled` | `false` | `POST /marketplace/signup` und `/login` per 307 an die Plattform |
| `PlatformAccess:Marketplace:RedirectRoot` | `false` | `GET /` aufs Portal statt auf `/docs` |

Auf der Plattform einrichten: das Produkt mit `ProductCode` anlegen, die Grants aus
`BoilerplateGrants.Sellable` in die Offers aufnehmen und den internen Key als Secret beim
Deployment setzen.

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
| `Boilerplate.Api.IntegrationTests` | jede Route über `WebApplicationFactory<Program>`, Key-Prüfung, Grants, Limits, Usage, Marketplace, OpenAPI, Scalar, MCP JSON-RPC |
| `Boilerplate.Api.EndToEndTests` | echter Kestrel-Port, `HttpClient` über TCP und das offizielle MCP-Client-SDK, Keys an |

Die Plattform ersetzt in den Tests nur `FakePlatform` am HTTP-Handler des Paket-Clients; Paket,
Cache, Limiter und Usage-Report laufen echt. Coverage lokal wie in CI:

```bash
dotnet test Boilerplate.slnx --settings coverage.runsettings --collect "XPlat Code Coverage" --results-directory TestResults
```

```bash
python3 scripts/coverage-gate.py TestResults 90 Middleware/GlobalExceptionMiddleware.cs Middleware/McpToolErrorFilter.cs Middleware/McpPlatformAccessFilter.cs
```

`.github/workflows/ci.yml` baut, führt die vier Suites und das Coverage-Gate aus, baut das Image
und macht einen Smoke-Test. In CI gilt `CI=true`: Restore gegen die Lock-Files, NuGet-Audit als
Fehler. Nach einer Paketänderung die Lock-Files lokal mit `dotnet restore` erneuern und mit
committen.

## Security-Scans

Drei Workflows laufen bei jedem PR auf `main`, montags um 03:23 UTC auf `main` (für neue Regeln und
CVEs) und auf Knopfdruck. Befunde stehen im Job-Log und in der Job-Summary.

| Workflow | Werkzeug | Prüft | Schlägt fehl bei |
|---|---|---|---|
| `sast.yml` | Semgrep (`p/security-audit`, `p/csharp`, `p/python`, `p/dockerfile`, `p/github-actions`) | handgeschriebener Code, Skripte, Dockerfile, Workflows | jedem Befund |
| `sca.yml` | Trivy | NuGet-Graph aus den Lock-Files, Lizenzen aller Pakete, OS- und .NET-Pakete des Production-Images | HIGH/CRITICAL-CVE, nicht erlaubter oder fehlender Lizenz |
| `dast.yml` | OWASP ZAP | das Production-Image in einem internen Docker-Netz, aktiver Scan aller Routen aus `/openapi/v1.json` | Medium/High-Alert oder unvollständigem Scan |

Zusätzlich bricht jeder Restore bei einer bekannten NuGet-Schwachstelle ab (NuGet-Audit,
`Directory.Build.props`).

- **Falsch-Positive:** Ein Semgrep-Befund, der kein Fehler ist, wird an seiner Zeile mit
  `nosemgrep: <regel>` und einer Begründung unterdrückt.
- **Pakete ohne Lizenzangabe:** Sie kommen nach Prüfung von Hand mit Begründung in `REVIEWED` in
  `sca.yml`.
- **DAST ohne Keys:** ZAP scannt mit `PlatformAccess:Enabled=false`, sonst endete jede Anfrage
  mit 401 vor dem Code. Die Key-Prüfung selbst testen das Paket und die Integrationstests.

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
4. `Controllers/<Name>Controller.cs` (dünn) mit `[EndpointName]` (Abrechnungsname) und
   `[RequirePlatformGrant(...)]`; der neue Grant kommt nach `BoilerplateGrants`. Soll die
   Operation auch ein MCP-Tool sein: eine Methode in `BoilerplateMcpTools` oder eine eigene
   Tool-Klasse mit demselben Grant in `.WithTools([...])`.
5. Tests: `<Name>ServiceTests` und `<Name>ControllerTests` (Unit), Aufruf jeder Route in
   `IntegrationTests`, bei kundenrelevanten Abläufen ein Schritt in `CustomerJourneyTests`.
6. Den Beispiel-Slice `Vat*` löschen, sobald der eigene steht.

Vor dem ersten Deployment: `ProductCode` auf der Plattform anlegen, `server.json` (Name, URL,
Version) anpassen und diese README auf den echten Dienst umschreiben.

## Offene Punkte

- Keine.
