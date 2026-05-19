FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["DriveFlow.sln", "./"]
COPY ["src/Shared/DriveFlow.Shared.Contracts/DriveFlow.Shared.Contracts.csproj", "src/Shared/DriveFlow.Shared.Contracts/"]
COPY ["src/Services/Fleet/DriveFlow.Fleet.Domain/DriveFlow.Fleet.Domain.csproj", "src/Services/Fleet/DriveFlow.Fleet.Domain/"]
COPY ["src/Services/Fleet/DriveFlow.Fleet.Application/DriveFlow.Fleet.Application.csproj", "src/Services/Fleet/DriveFlow.Fleet.Application/"]
COPY ["src/Services/Fleet/DriveFlow.Fleet.Infrastructure/DriveFlow.Fleet.Infrastructure.csproj", "src/Services/Fleet/DriveFlow.Fleet.Infrastructure/"]
COPY ["src/Services/Fleet/DriveFlow.Fleet.Api/DriveFlow.Fleet.Api.csproj", "src/Services/Fleet/DriveFlow.Fleet.Api/"]
RUN dotnet restore "src/Services/Fleet/DriveFlow.Fleet.Api/DriveFlow.Fleet.Api.csproj"
COPY . .
RUN dotnet publish "src/Services/Fleet/DriveFlow.Fleet.Api/DriveFlow.Fleet.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "DriveFlow.Fleet.Api.dll"]
