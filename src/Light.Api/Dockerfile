# 多阶段生产镜像
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY Light.sln ./
COPY src/Light.Domain/Light.Domain.csproj src/Light.Domain/
COPY src/Light.Application/Light.Application.csproj src/Light.Application/
COPY src/Light.Infrastructure/Light.Infrastructure.csproj src/Light.Infrastructure/
COPY src/Light.Api/Light.Api.csproj src/Light.Api/
RUN dotnet restore src/Light.Api/Light.Api.csproj
COPY src/ ./src/
RUN dotnet publish src/Light.Api/Light.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
RUN useradd -m -u 10001 appuser \
    && mkdir -p /app/data/uploads \
    && chown -R appuser:appuser /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER appuser
ENTRYPOINT ["dotnet", "Light.Api.dll"]
