using Microsoft.AspNetCore.Mvc;
namespace ClaimSettlement.Api.Controllers;

[ApiController]
[Route("claim-settlement")]
public sealed class ClaimSettlementController(ClaimSettlementService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(SettlementDecision), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Settle([FromBody] ClaimRequest request, CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.PolicyNumber)
            || request.ClaimAmount <= 0 || request.PropertyAgeYears < 0)
            return BadRequest(new { error = "PolicyNumber must not be blank, ClaimAmount must be greater than zero, and PropertyAgeYears must not be negative." });
        try
        {
            var decision = await service.SettleAsync(request, cancellationToken);
            return decision is null ? NotFound(new { error = "Policy not found." }) : Ok(decision);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        { return StatusCode(499); }
        catch (PolicyDependencyException)
        { return Problem(statusCode: 502, title: "Policy service unavailable", detail: "Unable to retrieve policy data."); }
    }
}
