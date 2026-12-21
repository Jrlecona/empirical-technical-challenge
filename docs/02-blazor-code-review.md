# Part B — Blazor WebAssembly code review

The component exposes a credential and writes protected health information (PHI) to the browser console. Its event binding also prevents compilation as written. After those fixes, loading and acknowledgement still need lifecycle, persistence, and failure handling changes.

## 1. Critical Security & Privacy

### Exposed API key in the WASM client

**Why it matters:** A constant embedded in a downloaded WASM application is public to its users. Moving the key into client configuration, obfuscating it, or adding it through a request handler does not make it secret. If the supplied key is real, revoke/rotate it and review its use. Do not reproduce it in documentation or replacement code.

**Correction:** Remove the key from the client. Authenticate staff through an established user authentication flow; keep upstream service credentials on the server. Both read and acknowledgement endpoints must authorize the authenticated staff member for the requested resident, and the acknowledgement endpoint must verify that the issue belongs to that resident. A client route or `[Authorize]` attribute alone cannot enforce this. See [Microsoft's Blazor security guidance](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/).

```csharp
// WASM: Http is configured centrally for the application's authenticated API.
// There is no shared service credential in this request or the client bundle.
using var request = new HttpRequestMessage(HttpMethod.Get,
    $"api/residents/{Uri.EscapeDataString(ResidentId)}/med-issues");
using var response = await Http.SendAsync(request, cancellationToken);
response.EnsureSuccessStatusCode();
```

### PHI logged to the browser console

**Why it matters:** The resident identifier and medication names disclose sensitive information to anyone with browser access and potentially to console collection or support tooling. Remove the `Console.WriteLine` entirely. Do not replace it with exceptions, response bodies, URLs, or telemetry containing the same data. Browser diagnostics are not a clinical audit trail.

```csharp
catch (HttpRequestException)
{
    // Render a generic message; don't log resident IDs, medications, or URLs.
    loadError = "Unable to load medication alerts. Please retry.";
}
```

Serve authenticated APIs over HTTPS. Avoid persisting PHI in browser storage or shared caches. Access-controlled clinical audit storage is a separate server responsibility.

## 2. Compilation & Runtime Bugs

### Event binding calls a method instead of supplying a callback

**Why it matters:** `@onclick="Acknowledge(issue)"` expresses an immediate invocation while building the render tree, rather than a deferred click handler. With the shown `void` return type, it normally fails compilation because the expression cannot supply an event callback. It should not be described as a working component that necessarily removes entries during rendering. If a render-time expression did mutate the collection, it could also invalidate the enumeration.

**Correction:** Supply a lambda and return `Task` for the asynchronous acknowledgement so Blazor can await it and rerender. See [Blazor event handling](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/event-handling/).

```razor
<button type="button" @onclick="() => AcknowledgeAsync(issue)">
    Acknowledge
</button>
```

### Null-forgiving `issues!` provides no runtime protection

**Why it matters:** `!` only suppresses nullable analysis. A JSON `null` response can leave `issues` null, and `issues!.Select(...)` then throws. The removal method likewise assumes state is available. The rendering guard protects its own branch but does not validate network data or make asynchronous state changes safe.

**Correction:** Maintain a non-null collection, model loading separately, and reject a null response explicitly. Define the API's empty result as `[]`, rather than conflating a malformed/null response with no alerts.

```csharp
private List<MedIssueDto> issues = new();
private bool loading = true;

var result = await response.Content.ReadFromJsonAsync<List<MedIssueDto>>(
    cancellationToken: cancellationToken);
issues = result ?? throw new JsonException("Expected an alert array.");
```

## 3. Lifecycle & HTTP Best Practices

### `async void OnInitialized` escapes the lifecycle task

**Why it matters:** Although the override can compile, Blazor cannot await its asynchronous continuation. Completion does not get the normal task-based lifecycle rendering and exception handling. `OnInitializedAsync` is suitable for parameter-independent initialization; this request depends on `ResidentId`.

**Correction:** Use `OnParametersSetAsync`, with a resident-change guard, so navigation that reuses the component loads the new resident. Reset old state before awaiting. Cancel superseded requests and ignore stale completions, including acknowledgement results. Cancel outstanding work when disposing. See [Blazor lifecycle guidance](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/lifecycle/).

```csharp
protected override Task OnParametersSetAsync() =>
    string.Equals(loadedResident, ResidentId, StringComparison.Ordinal)
        ? Task.CompletedTask
        : LoadAsync();
```

### Mutating shared `Http.DefaultRequestHeaders`

**Why it matters:** Changing injected client defaults affects other requests through that client. Repeated initialization can append duplicate header values, and credentials can be sent to unintended destinations. A request-specific header belongs on a request; stable base-address and authentication configuration belong in application startup or an established authentication handler.

**Correction:** Remove the API-key header entirely. Use a disposable `HttpRequestMessage` for per-request settings, as in category 1, and restrict authentication forwarding to the intended API. Configure `Http.BaseAddress` centrally.

### Unescaped route value and unhandled HTTP/JSON failures

**Why it matters:** Interpolating `ResidentId` directly into a URL can change the path or query interpretation. Network failures, non-success status codes, cancellation, and invalid JSON otherwise leave no useful recovery path. Encoding does not replace server-side identifier validation or authorization; reject invalid identifiers, including path traversal segments, according to the backend's identifier contract.

**Correction:** Validate the identifier, encode it as a single path segment using `Uri.EscapeDataString`, check response status, deserialize with cancellation, and display a generic retryable error. Treat navigation/disposal cancellation as expected; handle timeouts separately as failures. Do not show raw exception text or response bodies. The full component below implements this flow without changing shared headers.

## 4. Architecture & UX

### Client-only acknowledgement has no persistence or audit

**Why it matters:** Removing an item from a browser list neither records staff action nor changes the authoritative alert. Reloading can bring it back, and other staff never see the acknowledgement. Acknowledgement should not silently imply that medication was administered or alter the checker result.

**Correction:** Give persisted alert instances stable server-issued IDs. Use a separate API DTO, leaving the challenge's `Issue` signature unchanged. After the server confirms acknowledgement, remove the alert from the active list. On failure, retain it and offer retry. Disable duplicate clicks while saving.

```csharp
// Assumes a server-issued alert ID, not a list index or a medication/time key.
using var request = new HttpRequestMessage(HttpMethod.Post,
    $"api/residents/{Uri.EscapeDataString(resident)}/med-issues/{issue.Id:D}/acknowledge");
using var response = await Http.SendAsync(request, cancellationToken);
response.EnsureSuccessStatusCode();
issues.RemoveAll(i => i.Id == issue.Id); // Only after confirmed persistence.
```

The backend must authenticate and authorize the operation, persist acknowledgement and its audit record atomically, and make repeats idempotent. Record the staff identity from the authenticated principal and a server-generated timestamp, with access-controlled resident/alert references. Do not trust a staff ID or timestamp supplied by the browser. A disconnected/cancelled request may already have committed, so a retry must not duplicate audit events. The list endpoint should return active, unacknowledged alerts. If alerts are computed on demand, durable alert identity and acknowledgement storage must be designed before this endpoint can be implemented.

### Missing error, empty, and saving states

**Why it matters:** An empty list is ambiguous, failures can resemble permanent loading, and repeated clicks can submit duplicate actions. Time-only display can also confuse alerts across dates or offsets.

**Correction:** Render loading, retryable load failure, explicit empty state, acknowledgement failure, and per-alert saving feedback. Use `role="status"`/`role="alert"`, `type="button"`, and stable `@key` values. Show the date and API-provided UTC offset; a production UI should agree on the facility's clinical time zone rather than infer it from the browser. Preserve the API's required issue order.

```razor
@if (loading)
{
    <p role="status">Loading…</p>
}
else if (loadError is not null)
{
    <p role="alert">@loadError</p>
    <button type="button" @onclick="LoadAsync">Retry</button>
}
else if (issues.Count == 0)
{
    <p role="status">No medication alerts.</p>
}
```

## Refactored component

This is an illustrative .NET 8 Razor component, not a backend implementation. It assumes the host configures authentication, authorization services, and an `HttpClient` with the correct API base address and scoped user authentication. This example assumes bearer authentication; a cookie-based deployment additionally needs its established CSRF protection on the POST. No static API key is present in the browser.

The proposed GET contract returns a non-null JSON array of alerts with unique stable `Id` values, non-null display fields, and offset-bearing timestamps, ordered by `At`, then ordinal `ResidentId`. The POST contract returns success only after durable acknowledgement and audit persistence. These endpoints and the DTO are proposed integration contracts, not existing repository features. The challenge's `Issue` record stays unchanged.

```razor
@page "/residents/{ResidentId}/med-alerts"
@using System.Net.Http
@using System.Net.Http.Headers
@using System.Net.Http.Json
@using System.Text.Json
@using Microsoft.AspNetCore.Authorization
@attribute [Authorize]
@implements IDisposable
@inject HttpClient Http

<h3>Medication alerts</h3>

@if (loading)
{
    <p role="status">Loading…</p>
}
else if (loadError is not null)
{
    <p role="alert">@loadError</p>
    <button type="button" @onclick="LoadAsync">Retry</button>
}
else
{
    @if (acknowledgementError is not null)
    {
        <p role="alert">@acknowledgementError</p>
    }

    @if (issues.Count == 0)
    {
        <p role="status">No medication alerts.</p>
    }
    else
    {
        <ul>
            @foreach (var issue in issues)
            {
                <li @key="issue.Id">
                    @issue.Type: @issue.Medication at @issue.At.ToString("yyyy-MM-dd HH:mm zzz")
                    <button type="button" disabled="@saving.Contains(issue.Id)"
                            @onclick="() => AcknowledgeAsync(issue)">
                        @(saving.Contains(issue.Id) ? "Saving…" : "Acknowledge")
                    </button>
                </li>
            }
        </ul>
        @if (saving.Count > 0)
        {
            <p role="status">Saving acknowledgement…</p>
        }
    }
}

@code {
    [Parameter] public string ResidentId { get; set; } = "";

    // API DTO; does not replace the challenge's Issue record.
    public sealed record MedIssueDto(Guid Id, string Type, string Medication, DateTimeOffset At);

    private List<MedIssueDto> issues = new();
    private readonly HashSet<Guid> saving = new();
    private CancellationTokenSource? residentRequests;
    private string? loadedResident;
    private string? loadError;
    private string? acknowledgementError;
    private bool loading = true;
    private bool disposed;

    protected override Task OnParametersSetAsync() =>
        string.Equals(loadedResident, ResidentId, StringComparison.Ordinal)
            ? Task.CompletedTask
            : LoadAsync();

    private bool IsCurrent(CancellationTokenSource scope) =>
        !disposed && ReferenceEquals(residentRequests, scope);

    private async Task LoadAsync()
    {
        residentRequests?.Cancel();
        residentRequests?.Dispose();
        var scope = new CancellationTokenSource();
        residentRequests = scope;
        var token = scope.Token;
        var resident = ResidentId;
        loadedResident = resident;
        issues = new();
        saving.Clear();
        loading = true;
        loadError = null;
        acknowledgementError = null;

        // Apply any additional domain-specific identifier rules on the server.
        if (string.IsNullOrWhiteSpace(resident) || resident is "." or "..")
        {
            loadError = "A valid resident is required.";
            loading = false;
            return;
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"api/residents/{Uri.EscapeDataString(resident)}/med-issues");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            using var response = await Http.SendAsync(request, token);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<List<MedIssueDto>>(
                cancellationToken: token);
            if (IsCurrent(scope))
                issues = result ?? throw new JsonException("Expected an alert array.");
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded navigation/retry or component disposal.
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            if (IsCurrent(scope))
                loadError = "Unable to load medication alerts. Please retry.";
        }
        finally
        {
            if (IsCurrent(scope))
                loading = false;
        }
    }

    private async Task AcknowledgeAsync(MedIssueDto issue)
    {
        var scope = residentRequests;
        var resident = loadedResident;
        if (disposed || loading || scope is null || resident is null
            || !issues.Any(i => i.Id == issue.Id) || !saving.Add(issue.Id))
            return;

        var token = scope.Token;
        acknowledgementError = null;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post,
                $"api/residents/{Uri.EscapeDataString(resident)}/med-issues/{issue.Id:D}/acknowledge");
            using var response = await Http.SendAsync(request, token);
            response.EnsureSuccessStatusCode();
            if (IsCurrent(scope))
                issues.RemoveAll(i => i.Id == issue.Id);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // The server might have committed; a subsequent load is authoritative.
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            if (IsCurrent(scope))
                acknowledgementError = "Unable to confirm acknowledgement. Please retry.";
        }
        finally
        {
            if (IsCurrent(scope))
                saving.Remove(issue.Id);
        }
    }

    public void Dispose()
    {
        disposed = true;
        residentRequests?.Cancel();
        residentRequests?.Dispose();
    }
}
```

Generic messages deliberately omit PHI and raw server diagnostics. A full application can provide dedicated sign-in/access-denied handling for 401/403 responses, using its existing authentication flow. The refactor handles these as failures and does not present them as an empty alert list. Cancellation and stale-response checks protect UI state; they do not undo a server-side acknowledgement.
