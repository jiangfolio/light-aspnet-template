using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Light.Api.Tests.Modules.Demo;

public sealed class DemoTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public DemoTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task EchoGet_ReturnsRepeatedMessage()
    {
        var response = await _client.GetAsync("/api/v1/demo/echo?message=hi&count=2");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = doc.RootElement.GetProperty("data");
        Assert.Equal(0, doc.RootElement.GetProperty("code").GetInt32());
        Assert.Equal("hihi", data.GetProperty("result").GetString());
        Assert.Equal("2", data.GetProperty("count").GetString());
    }

    [Fact]
    public async Task EchoPost_EmptyMessage_ReturnsBizCode()
    {
        var content = new StringContent(
            """{"message":"   ","count":"1"}""",
            Encoding.UTF8,
            "application/json");
        var response = await _client.PostAsync("/api/v1/demo/echo", content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(1001, doc.RootElement.GetProperty("code").GetInt32());
    }
}
