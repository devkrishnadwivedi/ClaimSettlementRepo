namespace ClaimSettlement.Api;
public interface IPolicyGateway { Task<PolicyDetails?> GetPolicyAsync(string policyNumber, CancellationToken cancellationToken); }
public interface IDecisionRecorder { Task RecordAsync(SettlementDecision decision, CancellationToken cancellationToken); }
public sealed class PolicyDependencyException(string message, Exception? inner = null) : Exception(message, inner);
