using Light.Api.Common.Extensions;

// 先于 CreateBuilder 载入仓库根 .env，使 ConnectionStrings__* / Storage__* 等进入进程环境
HostExtensions.LoadDotEnv(Directory.GetCurrentDirectory());

var builder = WebApplication.CreateBuilder(args);
builder.AddLightApi();

var app = builder.Build();
app.UseLightApi();
app.Run();

/// <summary>供集成测试 WebApplicationFactory 使用。</summary>
public partial class Program;
