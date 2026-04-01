using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL;
using RupeeWise.Server;
using RupeeWise.Server.Commands;
using RupeeWise.Server.Interfaces;
using RupeeWise.Server.Middlewares;
using RupeeWise.Server.Queries;
using RupeeWise.Server.Repository;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<RupeeWiseDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();
builder.Host.UseSerilog();

builder.Services.AddScoped<ICardCommands, CardCommands>();
builder.Services.AddScoped<ICardQueries, CardQueries>();
builder.Services.AddScoped<IBankCommands, BankCommands>();
builder.Services.AddScoped<IBankQueries, BankQueries>();
builder.Services.AddScoped<IExpenseGroupCommands, ExpenseGroupCommands>();
builder.Services.AddScoped<IExpenseGroupQueries, ExpenseGroupQueries>();
builder.Services.AddScoped<ICashCommands, CashCommands>();
builder.Services.AddScoped<ICashQueries, CashQueries>();
builder.Services.AddScoped<IExpenseCommands, ExpenseCommands>();
builder.Services.AddScoped<IExpenseQueries, ExpenseQueries>();
builder.Services.AddScoped<IRepository, Repository>();


var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseDefaultFiles();
app.UseStaticFiles();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.MapFallbackToFile("/index.html");

app.Run();
