using System.Diagnostics;
using StockFlow.Infrastructure;

namespace StockFlow.Tests;

public sealed class PasswordServiceTests
{
    [Fact]
    public void Dummy_verification_costs_about_as_much_as_a_real_one()
    {
        var service = new PasswordService();
        var hash = service.Hash("Correct-Horse-2026!");
        service.VerifyAgainstDummy("warm-up");

        var real = Stopwatch.StartNew();
        service.Verify("Wrong-Password-1!", hash);
        real.Stop();
        var dummy = Stopwatch.StartNew();
        service.VerifyAgainstDummy("Wrong-Password-1!");
        dummy.Stop();

        // Both run BCrypt with the same work factor; allow generous slack for CI noise.
        Assert.InRange(dummy.Elapsed.TotalMilliseconds, real.Elapsed.TotalMilliseconds / 4, real.Elapsed.TotalMilliseconds * 4);
    }
}
