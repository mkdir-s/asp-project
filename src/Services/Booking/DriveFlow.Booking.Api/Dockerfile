FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["DriveFlow.sln", "./"]
COPY ["src/Shared/DriveFlow.Shared.Contracts/DriveFlow.Shared.Contracts.csproj", "src/Shared/DriveFlow.Shared.Contracts/"]
COPY ["src/Services/Booking/DriveFlow.Booking.Domain/DriveFlow.Booking.Domain.csproj", "src/Services/Booking/DriveFlow.Booking.Domain/"]
COPY ["src/Services/Booking/DriveFlow.Booking.Application/DriveFlow.Booking.Application.csproj", "src/Services/Booking/DriveFlow.Booking.Application/"]
COPY ["src/Services/Booking/DriveFlow.Booking.Infrastructure/DriveFlow.Booking.Infrastructure.csproj", "src/Services/Booking/DriveFlow.Booking.Infrastructure/"]
COPY ["src/Services/Booking/DriveFlow.Booking.Api/DriveFlow.Booking.Api.csproj", "src/Services/Booking/DriveFlow.Booking.Api/"]
RUN dotnet restore "src/Services/Booking/DriveFlow.Booking.Api/DriveFlow.Booking.Api.csproj"
COPY . .
RUN dotnet publish "src/Services/Booking/DriveFlow.Booking.Api/DriveFlow.Booking.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "DriveFlow.Booking.Api.dll"]
