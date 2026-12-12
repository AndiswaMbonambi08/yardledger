FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Project and lock files first, so the restore layer is cached
COPY Directory.Build.props ./
COPY src/YardLedger.Domain/YardLedger.Domain.csproj src/YardLedger.Domain/packages.lock.json src/YardLedger.Domain/
COPY src/YardLedger.Infrastructure/YardLedger.Infrastructure.csproj src/YardLedger.Infrastructure/packages.lock.json src/YardLedger.Infrastructure/
COPY src/YardLedger.Api/YardLedger.Api.csproj src/YardLedger.Api/packages.lock.json src/YardLedger.Api/
RUN dotnet restore src/YardLedger.Api/YardLedger.Api.csproj --locked-mode

COPY . .
RUN dotnet publish src/YardLedger.Api/YardLedger.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "YardLedger.Api.dll"]
