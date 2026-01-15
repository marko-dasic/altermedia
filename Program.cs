using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.EntityFrameworkCore;
using NewsAgency.Api;
using NewsAgency.Api.Database;
using NewsAgency.Api.Middleware;
using NewsAgency.Api.Options;
using NewsAgency.Api.Repositories;

Environment.SetEnvironmentVariable("DOTNET_USE_POLLING_FILE_WATCHER", "1");

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<UsersOptions>(builder.Configuration.GetSection("Users"));
builder.Services.Configure<LockingOptions>(builder.Configuration.GetSection("Locking"));

builder.Services.AddDbContext<NewsDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<INewsRepository, NewsRepository>();
builder.Services.AddScoped<ILockRepository, LockRepository>();

builder.Services
    .AddControllers()
    .AddJsonOptions(opts => { opts.JsonSerializerOptions.PropertyNamingPolicy = null; });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.OperationFilter<AddUserEmailHeaderOperationFilter>();
});

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<EmailUserMiddleware>();

app.MapControllers();

app.Run();
public partial class Program;

