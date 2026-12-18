namespace ClaimSettlement.Api;
public sealed class ClaimSettlementService(IPolicyGateway gateway, SettlementEvaluator evaluator, IDecisionRecorder recorder)
{
    public async Task<SettlementDecision?> SettleAsync(ClaimRequest claim, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var policy = await gateway.GetPolicyAsync(claim.PolicyNumber, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (policy is null) return null;
        var decision = evaluator.Evaluate(claim, policy);
        await recorder.RecordAsync(decision, cancellationToken);
        return decision;
    }
}
