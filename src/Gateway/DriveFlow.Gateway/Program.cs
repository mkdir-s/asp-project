var builder = WebApplication.CreateBuilder(args);

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "DriveFlow API Gateway",
    routes = new[]
    {
        "/api/auth/* -> Identity Service",
        "/api/cars/* -> Fleet Service",
        "/api/bookings/* -> Booking Service"
    }
}));
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "gateway" }));
app.MapReverseProxy();

app.Run();
