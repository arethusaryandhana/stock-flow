namespace StockFlow.WebAPI;

/// <summary>
/// Decides whether an actor may assign a role to a user account. The role name must be
/// normalized with <see cref="NormalizeRoleName"/> before both this check and persistence,
/// so the role that is checked is always the role that is stored.
/// </summary>
public static class RoleAssignmentPolicy
{
    public const string AdminRoleName = "Admin";

    /// <summary>Same normalization the user-management use case applies before saving.</summary>
    public static string NormalizeRoleName(string? roleName) => roleName?.Trim() ?? string.Empty;

    /// <param name="actorRole">The actor's current role name.</param>
    /// <param name="actorPermissions">The actor's current permission codes.</param>
    /// <param name="targetRolePermissions">
    /// Permission codes of the active role being assigned, or <c>null</c> when no active role
    /// with that exact name exists. An unknown role is always rejected (fail closed).
    /// </param>
    public static bool CanAssign(
        string actorRole,
        IEnumerable<string> actorPermissions,
        string normalizedRoleName,
        IReadOnlyCollection<string>? targetRolePermissions)
    {
        if (targetRolePermissions is null)
            return false;

        if (string.Equals(actorRole, AdminRoleName, StringComparison.Ordinal))
            return true;

        // Only Admins may grant the Admin role, regardless of how its permissions are configured.
        if (string.Equals(normalizedRoleName, AdminRoleName, StringComparison.OrdinalIgnoreCase))
            return false;

        return PermissionDelegationPolicy.CanDelegate(actorPermissions, targetRolePermissions);
    }
}
