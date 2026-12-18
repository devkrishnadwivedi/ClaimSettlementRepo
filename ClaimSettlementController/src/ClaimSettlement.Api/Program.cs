using ClaimSettlement.Api;
var builder = WebApplication.CreateBuilder(args);
var baseUrl = builder.Configuration["PolicyAdmin:BaseUrl"];
if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) ||
    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
    throw new InvalidOperationException("Configure PolicyAdmin:BaseUrl as an absolute HTTP(S) URL.");
builder.Services.AddControllers();
builder.Services.AddHttpClient<IPolicyGateway, HttpPolicyGateway>(client =>
{
    client.BaseAddress = new Uri(uri.AbsoluteUri.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddSingleton<SettlementEvaluator>();
builder.Services.AddSingleton<InMemoryDecisionRecorder>();
builder.Services.AddSingleton<IDecisionRecorder>(sp => sp.GetRequiredService<InMemoryDecisionRecorder>());
builder.Services.AddScoped<ClaimSettlementService>();
var app = builder.Build();
app.MapGet("/", () =>
    Results.Ok("Claim Settlement API is running successfully!"));
app.MapControllers();
app.MapGet("/claim-settlement",
    (string policyNumber, decimal claimAmount, int propertyAgeYears) =>
    {
        return Results.Ok(new
        {
            PolicyNumber = policyNumber,
            ClaimAmount = claimAmount,
            PropertyAgeYears = propertyAgeYears,
            Message = "API GET endpoint working successfully"
        });
    });
app.Run();
public partial class Program { }
