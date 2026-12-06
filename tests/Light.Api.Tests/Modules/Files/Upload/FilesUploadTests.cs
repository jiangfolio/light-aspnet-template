using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Light.Api.Tests.Modules.Files.Upload;

public sealed class FilesUploadTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _uploadRoot;

    public FilesUploadTests(WebApplicationFactory<Program> factory)
    {
        _uploadRoot = Path.Combine(Path.GetTempPath(), "light-aspnet-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_uploadRoot);
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Storage:Driver"] = "local",
                    ["Storage:LocalRoot"] = _uploadRoot,
                    ["Storage:MaxSizeMb"] = "10",
                    ["Storage:AllowedExtensions"] = "txt,png,jpg",
                });
            });
        });
    }

    [Fact]
    public async Task MultipartUpload_ThenDownload_Roundtrip()
    {
        var client = _factory.CreateClient();
        using var form = new MultipartFormDataContent();
        var bytes = Encoding.UTF8.GetBytes("hello-light");
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(fileContent, "file", "hello.txt");

        var upload = await client.PostAsync("/api/v1/files/upload", form);
        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        using var uploadDoc = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        Assert.Equal(0, uploadDoc.RootElement.GetProperty("code").GetInt32());
        var objectKey = uploadDoc.RootElement.GetProperty("data").GetProperty("object_key").GetString();
        Assert.False(string.IsNullOrWhiteSpace(objectKey));

        var download = await client.GetAsync($"/api/v1/files/download?object_key={Uri.EscapeDataString(objectKey!)}");
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        var body = await download.Content.ReadAsStringAsync();
        Assert.Equal("hello-light", body);
    }

    [Fact]
    public async Task Prepare_LocalDirect_ThenComplete()
    {
        var client = _factory.CreateClient();
        var prepareContent = new StringContent(
            """{"filename":"a.txt","content_type":"text/plain","size":"5"}""",
            Encoding.UTF8,
            "application/json");
        var prepare = await client.PostAsync("/api/v1/files/prepare", prepareContent);
        Assert.Equal(HttpStatusCode.OK, prepare.StatusCode);
        using var prepareDoc = JsonDocument.Parse(await prepare.Content.ReadAsStringAsync());
        var data = prepareDoc.RootElement.GetProperty("data");
        Assert.False(data.GetProperty("direct").GetBoolean());
        var objectKey = data.GetProperty("object_key").GetString()!;
        var uploadUrl = data.GetProperty("upload_url").GetString()!;

        var put = new ByteArrayContent(Encoding.UTF8.GetBytes("hello"));
        put.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        put.Headers.TryAddWithoutValidation("X-Filename", "a.txt");
        var direct = await client.PutAsync(uploadUrl, put);
        Assert.Equal(HttpStatusCode.OK, direct.StatusCode);

        var completeContent = new StringContent(
            $"{{\"object_key\":\"{objectKey}\"}}",
            Encoding.UTF8,
            "application/json");
        var complete = await client.PostAsync("/api/v1/files/complete", completeContent);
        Assert.Equal(HttpStatusCode.OK, complete.StatusCode);
        using var completeDoc = JsonDocument.Parse(await complete.Content.ReadAsStringAsync());
        Assert.Equal(0, completeDoc.RootElement.GetProperty("code").GetInt32());
        Assert.Equal("5", completeDoc.RootElement.GetProperty("data").GetProperty("size").GetString());
    }
}
