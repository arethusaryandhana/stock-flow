namespace StockFlow.WebAPI;

public static class RuntimeConfigurationGuard
{
    public static void Validate(IHostEnvironment environment, IConfiguration configuration)
    {
        var seedDemo = configuration.GetValue<bool>("SeedData:Demo");
        var exposeResetToken = configuration.GetValue<bool>("PasswordReset:ExposeResetToken");
        var applyMigrations = configuration.GetValue<bool>("Database:ApplyMigrations");

        // A public demo runs with production settings, so demo data is also allowed there, but only
        // together with Demo:Enabled, which locks the shared demo accounts against takeover.
        if (!environment.IsDevelopment() && seedDemo && !DemoMode.IsEnabled(configuration))
        {
            throw new InvalidOperationException(
                "SeedData:Demo hanya boleh diaktifkan di environment Development atau bersama Demo:Enabled.");
        }

        if (!environment.IsDevelopment() && exposeResetToken)
        {
            throw new InvalidOperationException(
                "PasswordReset:ExposeResetToken hanya boleh diaktifkan di environment Development.");
        }

        if (environment.IsProduction() && applyMigrations)
        {
            throw new InvalidOperationException(
                "Database:ApplyMigrations harus false di Production. Jalankan migrasi sebagai langkah rilis terkontrol.");
        }
    }
}
