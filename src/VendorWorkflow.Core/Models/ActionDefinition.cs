namespace VendorWorkflow.Core.Models;

public sealed record ActionDefinition(string Name, RiskLevel MinimumRisk, IReadOnlySet<Role> AllowedRoles);
