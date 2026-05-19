FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["DriveFlow.sln", "./"]
COPY ["src/Services/Identity/DriveFlow.Identity.Domain/DriveFlow.Identity.Domain.csproj", "src/Services/Identity/DriveFlow.Identity.Domain/"]
COPY ["src/Services/Identity/DriveFlow.Identity.Application/DriveFlow.Identity.Application.csproj", "src/Services/Identity/DriveFlow.Identity.Application/"]
COPY ["src/Services/Identity/DriveFlow.Identity.Infrastructure/DriveFlow.Identity.Infrastructure.csproj", "src/Services/Identity/DriveFlow.Identity.Infrastructure/"]
COPY ["src/Services/Identity/DriveFlow.Identity.Api/DriveFlow.Identity.Api.csproj", "src/Services/Identity/DriveFlow.Identity.Api/"]
RUN dotnet restore "src/Services/Identity/DriveFlow.Identity.Api/DriveFlow.Identity.Api.csproj"
COPY . .
RUN dotnet publish "src/Services/Identity/DriveFlow.Identity.Api/DriveFlow.Identity.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "DriveFlow.Identity.Api.dll"]
