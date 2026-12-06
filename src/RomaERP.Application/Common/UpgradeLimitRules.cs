using RomaERP.Application.Common.Interfaces;

namespace RomaERP.Application.Common;

/// <summary>Which limits of a free plan are worth telling the owner about. A limit of 1 is skipped: every new company has its one login and its one
/// branch from the first minute, so "1 of 1" would be a red warning on day one that means nothing. What is left is what a customer actually runs
/// into: employees (free HR), and the second login or branch of the other free plans.</summary>
public static class UpgradeLimitRules
{
    public record ReachedLimit(string Kind, int Used, int Limit);

    public static List<ReachedLimit> Reached(PlanUsageDto? usage)
    {
        var reached = new List<ReachedLimit>();
        if (usage is null) return reached;
        if (usage.IncludedEmployees > 1 && usage.UsedEmployees >= usage.IncludedEmployees) reached.Add(new("employees", usage.UsedEmployees, usage.IncludedEmployees));
        if (usage.IncludedUsers > 1 && usage.UsedUsers >= usage.IncludedUsers) reached.Add(new("users", usage.UsedUsers, usage.IncludedUsers));
        if (usage.IncludedBranches > 1 && usage.UsedBranches >= usage.IncludedBranches) reached.Add(new("branches", usage.UsedBranches, usage.IncludedBranches));
        return reached;
    }
}
