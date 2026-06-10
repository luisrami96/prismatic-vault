namespace PrismaticVault;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Any(a => string.Equals(a, "--smoke-test", StringComparison.OrdinalIgnoreCase)))
        {
            return SmokeTests.Run();
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new GameForm());
        return 0;
    }
}
