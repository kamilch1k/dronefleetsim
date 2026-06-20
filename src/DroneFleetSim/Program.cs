using System.Text.Json;
using DroneFleetSim;

var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
{
    WriteIndented = true
};

if (args.Length >= 2 && args[0] == "--simulate")
{
    var inputPath = ResolvePath(args[1]);
    var scenario = await JsonSerializer.DeserializeAsync<FleetScenario>(
        File.OpenRead(inputPath),
        options);

    if (scenario is null)
    {
        Console.Error.WriteLine("could not read scenario");
        return 2;
    }

    var report = new FleetScheduler().Simulate(scenario);
    Console.WriteLine(JsonSerializer.Serialize(report, options));
    return report.Feasible ? 0 : 1;
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.WriteIndented = true);
builder.Services.AddSingleton<FleetScheduler>();

var app = builder.Build();
var openApiPath = ResolvePath("docs/openapi.json");

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/openapi.json", () => Results.File(openApiPath, "application/json"));
app.MapPost("/api/simulate", (FleetScenario scenario, FleetScheduler scheduler) =>
{
    var report = scheduler.Simulate(scenario);
    return report.Feasible ? Results.Ok(report) : Results.UnprocessableEntity(report);
});

app.Run();

return 0;

static string ResolvePath(string path)
{
    if (File.Exists(path))
    {
        return Path.GetFullPath(path);
    }

    var dir = new DirectoryInfo(Environment.CurrentDirectory);
    while (dir is not null)
    {
        var candidate = Path.Combine(dir.FullName, path);
        if (File.Exists(candidate))
        {
            return candidate;
        }
        dir = dir.Parent;
    }

    throw new FileNotFoundException($"Could not resolve {path} from {Environment.CurrentDirectory}", path);
}

public partial class Program;
