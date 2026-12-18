# Claim Settlement API: Controller-based .NET 8 solution

The original Minimal API `MapPost` endpoint has been replaced by `Controllers/ClaimSettlementController.cs` using `[ApiController]`, `[HttpPost]` and `[Route("claim-settlement")]`. `Program.cs` registers `AddControllers()` and `MapControllers()`; no duplicate `MapPost` route exists. The request and response contract and settlement rules remain unchanged.

## Projects
- `src/ClaimSettlement.Api`: controller, service, pure evaluator, HTTP policy gateway, in-memory recorder.
- `MockPolicyAdmin`: optional local stub of external Policy Admin System, returning an active policy with coverage 10000 for `POL123` and 404 otherwise.
- `tests/ClaimSettlement.Tests`: xUnit business rule and controller integration tests using injected fakes; no network needed.

## Run locally (two terminals)
Requires .NET 8 SDK. From the extracted folder:

Terminal 1:
```bash
dotnet run --project MockPolicyAdmin --urls http://localhost:5055
```
Check `http://localhost:5055/policies/POL123`.

Terminal 2:
```bash
dotnet run --project src/ClaimSettlement.Api --urls http://localhost:5000
```
Check `http://localhost:5000/` for a health greeting. The settlement route accepts **POST only**, not a browser GET with query parameters.

In Bruno, send `POST http://localhost:5000/claim-settlement` with `Content-Type: application/json` and JSON body:
```json
{"policyNumber":"POL123","claimAmount":2500,"propertyAgeYears":10}
```
Expected HTTP 200:
```json
{"policyNumber":"POL123","isApproved":true,"statusReason":"Auto-Settled"}
```

## Configuration
`src/ClaimSettlement.Api/appsettings.json` sets `PolicyAdmin:BaseUrl` to `http://localhost:5055/`. Override via `PolicyAdmin__BaseUrl` environment variable to point to the real external system. The mock is only for local development.

## API status codes
- 200: decision evaluated and recorded (including review decisions).
- 400: invalid request or malformed JSON.
- 404: policy missing; no decision recorded.
- 502: external policy dependency failure; no decision recorded.
- 499: request cancellation when a response is still possible; normally client has disconnected.

Cancellation is passed to the policy lookup and recorder. A decision already enqueued cannot be rolled back. In-memory recording does not survive restart.

## Tests
```bash
dotnet test tests/ClaimSettlement.Tests/ClaimSettlement.Tests.csproj
```
Tests verify the five supplied examples, threshold boundaries, status precedence, validation, success recording, missing policy, dependency failure, and cancellation. Tests replace the external policy gateway with fakes.
