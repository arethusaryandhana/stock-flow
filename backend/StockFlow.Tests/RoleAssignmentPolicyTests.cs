using StockFlow.WebAPI;

namespace StockFlow.Tests;

public sealed class RoleAssignmentPolicyTests
{
    private static readonly string[] UserManager = ["menu.users", "action.users.manage"];

    [Theory]
    [InlineData("Admin ", "Admin")]
    [InlineData(" Manager", "Manager")]
    [InlineData("\tStaff\n", "Staff")]
    [InlineData(null, "")]
    public void NormalizeRoleName_matches_the_name_that_is_persisted(string? raw, string expected)
    {
        Assert.Equal(expected, RoleAssignmentPolicy.NormalizeRoleName(raw));
    }

    [Fact]
    public void Unknown_role_is_rejected_even_for_admin()
    {
        Assert.False(RoleAssignmentPolicy.CanAssign("Admin", [], "Admin​", null));
        Assert.False(RoleAssignmentPolicy.CanAssign("Custom", UserManager, "Ghost", null));
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("admin")]
    public void Non_admin_cannot_assign_admin_even_with_matching_permissions(string roleName)
    {
        Assert.False(RoleAssignmentPolicy.CanAssign("Custom", UserManager, roleName, []));
    }

    [Fact]
    public void Non_admin_cannot_assign_a_role_with_permissions_they_lack()
    {
        Assert.False(RoleAssignmentPolicy.CanAssign(
            "Custom", UserManager, "Manager", ["menu.users", "menu.settings"]));
    }

    [Fact]
    public void Non_admin_can_assign_a_role_within_their_permissions()
    {
        Assert.True(RoleAssignmentPolicy.CanAssign("Custom", UserManager, "Viewer", ["menu.users"]));
    }

    [Fact]
    public void Admin_can_assign_any_existing_role()
    {
        Assert.True(RoleAssignmentPolicy.CanAssign("Admin", [], "Admin", ["menu.settings"]));
    }

    [Fact]
    public void Whitespace_padded_admin_is_rejected_after_normalization()
    {
        // Regression: "Admin " used to skip the delegation check and was then trimmed and saved as Admin.
        var normalized = RoleAssignmentPolicy.NormalizeRoleName("Admin ");
        Assert.False(RoleAssignmentPolicy.CanAssign("Custom", UserManager, normalized, ["menu.users"]));
    }
}
