var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.MapGet("/policies/{policyNumber}", (string policyNumber) =>
    policyNumber == "POL123" ? Results.Ok(new { coverageLimit = 10000m, isActive = true })
    : Results.NotFound());
app.Run();
