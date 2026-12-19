using EntityMapper.Core.Extensions;
using EntityMapper.APISample.Application.Interfaces;
using EntityMapper.APISample.Application.Services;
using EntityMapper.APISample.Domain.Entities;
using EntityMapper.APISample.Domain.Interfaces;
using EntityMapper.APISample.Infrastructure.Data;
using EntityMapper.APISample.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

string connectionString = builder.Configuration.GetConnectionString("SampleDatabase")
    ?? "Data Source=EntityMapperApiSample;Mode=Memory;Cache=Shared";

builder.Services.AddSingleton(_ =>
{
    SqliteConnection connection = new(connectionString);
    connection.Open();
    return connection;
});
builder.Services.AddDbContext<SampleDbContext>(options =>
    options.UseSqlite(connectionString).UseMapping());
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserService, UserService>();

WebApplication app = builder.Build();

using (IServiceScope scope = app.Services.CreateScope())
{
    _ = scope.ServiceProvider.GetRequiredService<SqliteConnection>();
    SampleDbContext db = scope.ServiceProvider.GetRequiredService<SampleDbContext>();
    db.Database.EnsureCreated();

    if (!db.Users.Any())
    {
        db.Users.Add(new User
        {
            UserName = "ada",
            Email = "ada@example.com",
            RefreshTokens = [new RefreshToken { ExpiresOn = new DateTimeOffset(2027, 12, 31, 0, 0, 0, TimeSpan.Zero) }]
        });
        db.SaveChanges();
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapControllers();
app.Run();
