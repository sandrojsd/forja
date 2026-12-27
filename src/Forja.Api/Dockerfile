FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Forja.sln ./
COPY src/Forja.Domain/Forja.Domain.csproj src/Forja.Domain/
COPY src/Forja.Application/Forja.Application.csproj src/Forja.Application/
COPY src/Forja.Infrastructure/Forja.Infrastructure.csproj src/Forja.Infrastructure/
COPY src/Forja.Api/Forja.Api.csproj src/Forja.Api/
COPY tests/Forja.Tests/Forja.Tests.csproj tests/Forja.Tests/

RUN dotnet restore src/Forja.Api/Forja.Api.csproj

COPY src/ src/
COPY tests/ tests/

RUN dotnet publish src/Forja.Api/Forja.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Forja.Api.dll"]
