using EntityMapper.APISample.Application;
using EntityMapper.APISample.Infrastructure;
using EntityMapper.APISample.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

namespace EntityMapper.APISample
{
    public static class Program
    {
        public static void Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            builder.Services.RegisterApplication();
            builder.Services.RegisterInfrastructure(builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("The connection string does not exist!"));

            builder.Services.AddControllers().AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
            });

            builder.Services.AddOpenApi();
            builder.Services.AddProblemDetails();

            WebApplication app = builder.Build();

            using (IServiceScope scope = app.Services.CreateScope())
            {
                _ = scope.ServiceProvider.GetRequiredService<SqliteConnection>();
                ApplicationDBContext context = scope.ServiceProvider.GetRequiredService<ApplicationDBContext>();

                context.Database.EnsureCreated();
                context.Seed();
            }

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseExceptionHandler();
            app.UseStatusCodePages();
            app.UseHttpsRedirection();

            app.MapControllers();
            app.Run();
        }
    }
}