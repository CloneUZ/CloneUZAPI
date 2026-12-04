using System.Text.Json.Serialization;
using CloneUZ.API.Hubs;
using CloneUZ.API.Hubs.Notifiers;
using CloneUZ.BLL.Interfaces;
using CloneUZ.BLL.Services;
using CloneUZ.DAL;
using CloneUZ.DAL.Interfaces;
using CloneUZ.DAL.Repositories;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        policy
            .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddDbContext<AppDBContext>(options => 
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
        b=>b.MigrationsAssembly("CloneUZ.DAL")));
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
{
    var config = ConfigurationOptions.Parse(builder.Configuration.GetConnectionString("Redis")!);
    config.AbortOnConnectFail = false;
    return ConnectionMultiplexer.Connect(config);
});
builder.Services.AddSingleton<ITicketDraftLockService, TicketDraftLockService>();
builder.Services.AddSingleton(TimeProvider.System);


builder.Services.AddScoped<IRouteRepository, RouteRepository>();
builder.Services.AddScoped<ITrainRunRepository, TrainRunRepository>();

builder.Services.AddScoped<IRouteService, RouteService>();
builder.Services.AddScoped<ITrainRunService,TrainRunService>();

builder.Services.AddSignalR()
    .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .AddStackExchangeRedis(builder.Configuration.GetConnectionString("Redis")!,
        o => o.Configuration.ChannelPrefix = RedisChannel.Literal("cloneuz"));

builder.Services.AddSingleton<ICustomTicketsNotifier,CustomTicketsNotifier>();
var app = builder.Build();

app.UseCors("FrontendCors");
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseStaticFiles();
    app.MapSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();
app.MapHub<CustomTicketsHub>(CustomTicketsHub.Path).RequireCors("FrontendCors");

app.Run();
