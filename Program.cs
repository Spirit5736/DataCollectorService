using DataCollectorService.DbContexts;
using DataCollectorService.Interfaces;
using DataCollectorService.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<KlineDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<IKlineService, KlineService>();
builder.Services.AddScoped<ITradeService, TradeService>();
builder.Services.AddSingleton<RabbitMQService>();

builder.Services.AddHttpClient();

builder.Services.AddHostedService<OrderUpdateService>();

builder.Services.AddControllers();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<KlineDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseRouting();
app.UseAuthorization();

app.MapControllers();

var rabbitMQService = app.Services.GetRequiredService<RabbitMQService>();
await rabbitMQService.InitializeAsync();
var lifetime = app.Lifetime;
lifetime.ApplicationStopping.Register(() => rabbitMQService.StopConsuming());
await rabbitMQService.StartConsumingAsync(app.Lifetime.ApplicationStopping);

app.Run();
