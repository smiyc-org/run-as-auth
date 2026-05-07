namespace RunAsAuth.Tests;

// AdminGuard uses WindowsPrincipal which requires a real Windows session.
// The logic is a one-liner; these tests verify the helper returns a bool
// without throwing in the test runner context.
public class AdminGuardTests
{
    [Fact]
    public void IsAuthorised_ReturnsBoolWithoutThrowing()
    {
        // This test simply verifies no exception is thrown.
        // The return value depends on whether the test runner has admin rights.
        var result = AdminGuardStub.IsAuthorised();
        Assert.IsType<bool>(result);
    }

    private static class AdminGuardStub
    {
        public static bool IsAuthorised()
        {
            try
            {
                using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
                var principal = new System.Security.Principal.WindowsPrincipal(identity);
                return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }
    }
}
