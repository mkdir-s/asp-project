FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["DriveFlow.sln", "./"]
COPY ["src/Gateway/DriveFlow.Gateway/DriveFlow.Gateway.csproj", "src/Gateway/DriveFlow.Gateway/"]
RUN dotnet restore "src/Gateway/DriveFlow.Gateway/DriveFlow.Gateway.csproj"
COPY . .
RUN dotnet publish "src/Gateway/DriveFlow.Gateway/DriveFlow.Gateway.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "DriveFlow.Gateway.dll"]
