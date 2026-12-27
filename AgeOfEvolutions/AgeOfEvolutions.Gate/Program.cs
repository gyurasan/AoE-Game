using AgeOfEvolutions.Gate;

var options = GateOptions.FromEnvironment(Environment.GetEnvironmentVariable);
// Für den Healthcheck des Containers: Das schlanke Image hat weder curl noch wget
if (args.Contains("--health"))
{
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    try
    {
        return (await http.GetAsync($"http://127.0.0.1:{options.PublicPort}/health")).IsSuccessStatusCode ? 0 : 1;
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        return 1;
    }
}

GateApp.Build(options, new Accounts(options.DataFile)).Run();
return 0;