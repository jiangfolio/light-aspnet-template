using Light.Api.Common.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.AddLightApi();

var app = builder.Build();
app.UseLightApi();
app.Run();

/// <summary>供集成测试 WebApplicationFactory 使用。</summary>
public partial class Program;
