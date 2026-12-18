using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
namespace ClaimSettlement.Api;
public sealed class HttpPolicyGateway(HttpClient client) : IPolicyGateway
{
    public async Task<PolicyDetails?> GetPolicyAsync(string policyNumber, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.GetAsync($"policies/{Uri.EscapeDataString(policyNumber)}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            if (!response.IsSuccessStatusCode) throw new PolicyDependencyException("Policy lookup failed.");
            // Explicitly check required JSON properties to avoid silently treating missing isActive as false.
            using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = document.RootElement;
            if (!root.TryGetProperty("coverageLimit", out var coverage) || !coverage.TryGetDecimal(out var limit)
                || limit < 0 || !root.TryGetProperty("isActive", out var active)
                || (active.ValueKind != JsonValueKind.True && active.ValueKind != JsonValueKind.False))
                throw new PolicyDependencyException("Invalid policy response.");
            return new PolicyDetails(limit, active.GetBoolean());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (PolicyDependencyException) { throw; }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException or NotSupportedException)
        { throw new PolicyDependencyException("Policy service unavailable.", ex); }
    }
}
