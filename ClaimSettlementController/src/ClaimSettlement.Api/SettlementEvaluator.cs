namespace ClaimSettlement.Api;
public sealed class SettlementEvaluator
{
    public SettlementDecision Evaluate(ClaimRequest claim, PolicyDetails policy)
    {
        ArgumentNullException.ThrowIfNull(claim);
        ArgumentNullException.ThrowIfNull(policy);
        string reason = !policy.IsActive ? "Policy Inactive"
            : claim.ClaimAmount > policy.CoverageLimit ? "Coverage Limit Exceeded"
            : claim.ClaimAmount > (claim.PropertyAgeYears <= 30 ? 3000m : 1000m) ? "Adjuster Review Required"
            : "Auto-Settled";
        return new(claim.PolicyNumber, reason == "Auto-Settled", reason);
    }
}
