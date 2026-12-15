var builder = WebApplication.CreateBuilder(args);

// Routes and downstream addresses come from the "ReverseProxy" config section.
// Local (devcontainer) addresses live in appsettings.json; docker-compose overrides them with env vars.
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapReverseProxy();

app.Run();
