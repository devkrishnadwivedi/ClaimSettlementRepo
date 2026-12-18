using System.Net;
using System.Net.Http.Json;
using ClaimSettlement.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;
namespace ClaimSettlement.Tests;
public class SettlementTests
{
    [Theory]
    [InlineData(false,10000,500,10,false,"Policy Inactive")]
    [InlineData(true,1000,1500,10,false,"Coverage Limit Exceeded")]
    [InlineData(true,10000,3500,10,false,"Adjuster Review Required")]
    [InlineData(true,10000,1500,35,false,"Adjuster Review Required")]
    [InlineData(true,10000,2500,10,true,"Auto-Settled")]
    [InlineData(true,10000,3000,30,true,"Auto-Settled")]
    [InlineData(true,10000,1000,31,true,"Auto-Settled")]
    [InlineData(true,10000,1001,31,false,"Adjuster Review Required")]
    [InlineData(false,100,5000,40,false,"Policy Inactive")]
    public void Rules(bool active,int coverage,int amount,int age,bool approved,string reason)
    {
        var actual = new SettlementEvaluator().Evaluate(new("POL123",amount,age),new(coverage,active));
        Assert.Equal(approved,actual.IsApproved);
        Assert.Equal(reason,actual.StatusReason);
    }
    [Fact]
    public async Task Controller_returns_200_and_records_decision()
    {
        await using var factory = new Factory(new Gateway(new(10000,true)));
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/claim-settlement",new ClaimRequest("POL123",2500,10));
        Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        Assert.Equal("Auto-Settled",(await response.Content.ReadFromJsonAsync<SettlementDecision>())!.StatusReason);
        Assert.Single(factory.Services.GetRequiredService<InMemoryDecisionRecorder>().Snapshot());
    }
    [Fact]
    public async Task Controller_returns_404_without_recording()
    {
        await using var factory = new Factory(new Gateway(null));
        var response = await factory.CreateClient().PostAsJsonAsync("/claim-settlement",new ClaimRequest("missing",100,1));
        Assert.Equal(HttpStatusCode.NotFound,response.StatusCode);
        Assert.Empty(factory.Services.GetRequiredService<InMemoryDecisionRecorder>().Snapshot());
    }
    [Fact]
    public async Task Controller_returns_502_without_recording()
    {
        await using var factory = new Factory(new FailingGateway());
        var response = await factory.CreateClient().PostAsJsonAsync("/claim-settlement",new ClaimRequest("POL123",100,1));
        Assert.Equal(HttpStatusCode.BadGateway,response.StatusCode);
        Assert.Empty(factory.Services.GetRequiredService<InMemoryDecisionRecorder>().Snapshot());
    }
    [Theory]
    [InlineData("",100,1)]
    [InlineData("POL123",0,1)]
    [InlineData("POL123",100,-1)]
    public async Task Controller_rejects_invalid_request(string policy,int amount,int age)
    {
        await using var factory = new Factory(new Gateway(new(10000,true)));
        var response = await factory.CreateClient().PostAsJsonAsync("/claim-settlement",new ClaimRequest(policy,amount,age));
        Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
        Assert.Empty(factory.Services.GetRequiredService<InMemoryDecisionRecorder>().Snapshot());
    }
    [Fact]
    public async Task Cancellation_prevents_recording()
    {
        var recorder = new InMemoryDecisionRecorder();
        using var cts = new CancellationTokenSource(); cts.Cancel();
        var service = new ClaimSettlementService(new Gateway(new(10000,true)),new SettlementEvaluator(),recorder);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.SettleAsync(new("POL123",100,1),cts.Token));
        Assert.Empty(recorder.Snapshot());
    }
    private sealed class Gateway(PolicyDetails? policy) : IPolicyGateway
    {
        public Task<PolicyDetails?> GetPolicyAsync(string number,CancellationToken ct)
        { ct.ThrowIfCancellationRequested(); return Task.FromResult(policy); }
    }
    private sealed class FailingGateway : IPolicyGateway
    { public Task<PolicyDetails?> GetPolicyAsync(string number,CancellationToken ct) => throw new PolicyDependencyException("unavailable"); }
    private sealed class Factory(IPolicyGateway gateway) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.ConfigureServices(services =>
        { services.RemoveAll<IPolicyGateway>(); services.AddSingleton(gateway); });
    }
}
