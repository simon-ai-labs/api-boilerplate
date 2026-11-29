namespace Boilerplate.Api;

/// <summary>
/// Entry point and composition root.
/// </summary>
/// <remarks>
/// Not <c>static</c> so that <c>WebApplicationFactory&lt;Program&gt;</c> hosts exactly this
/// composition in the integration and end-to-end tests. Everything is wired up in
/// <see cref="BoilerplateServiceCollectionExtensions"/> and
/// <see cref="BoilerplateApplicationExtensions"/>; this file only orders the two.
/// </remarks>
public partial class Program
{
    /// <summary>Starts the API.</summary>
    /// <param name="args">Command line arguments.</param>
    /// <returns>A task that completes when the host shuts down.</returns>
    public static async Task Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
        builder.Services.AddBoilerplate(builder.Configuration);

        WebApplication application = builder.Build();
        application.UseBoilerplate();

        await application.RunAsync().ConfigureAwait(false);
    }
}
