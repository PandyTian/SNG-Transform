
    using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using System.Data.Entity;
using Newtonsoft.Json;

namespace Bookstore
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add configuration sources
            builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
            builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);
            builder.Configuration.AddEnvironmentVariables();

            // Store configuration in static ConfigurationManager
            ConfigurationManager.Configuration = builder.Configuration;

            // Configure database connection for EF6
            builder.Services.AddScoped<DbContext>(provider =>
            {
                // Use the connection string from configuration
                var connectionString = builder.Configuration.GetConnectionString("BookstoreDatabaseConnection");
                // Create and return an EF6 DbContext instance
                return new DbContext(connectionString ?? "name=BookstoreDatabaseConnection");
            });

            // Add services to the container (formerly ConfigureServices)
            builder.Services.AddControllersWithViews(options =>
            {
                // Configure MVC options based on Web.config settings
                var clientValidationEnabled = builder.Configuration.GetValue<bool>("ClientValidationEnabled", true);
                // Note: UnobtrusiveJavaScriptEnabled is removed as per requirement 17
            });

            // Register filters (equivalent to FilterConfig.RegisterGlobalFilters)
            builder.Services.Configure<MvcOptions>(options =>
            {
                // Add global filters here if needed
                // options.Filters.Add(new HandleErrorAttribute());
            });

            // Add services based on configuration
            ConfigureServices(builder.Services, builder.Configuration);

            // Register areas
            builder.Services.Configure<RouteOptions>(options =>
            {
                options.LowercaseUrls = true;
                options.LowercaseQueryStrings = false;
            });

            var app = builder.Build();

            // Configure the HTTP request pipeline (formerly Configure method)
            string environment = app.Configuration.GetValue<string>("Environment", "Development");
            if (environment == "Development" || app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            // Global error handling (equivalent to Application_Error)
            app.Use(async (context, next) =>
            {
                try
                {
                    await next();
                }
                catch (Exception ex)
                {
                    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
                    logger.LogError(ex, "Unhandled exception occurred");
                    throw;
                }
            });

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthorization();

            // Register routes (equivalent to RouteConfig.RegisterRoutes)
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            // Register area routes
            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }

        private static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
        {
            // Configure services based on appSettings
            var authService = configuration.GetValue<string>("Services/Authentication", "local");
            var dbService = configuration.GetValue<string>("Services/Database", "local");
            var fileService = configuration.GetValue<string>("Services/FileService", "local");
            var imageValidationService = configuration.GetValue<string>("Services/ImageValidationService", "local");
            var loggingService = configuration.GetValue<string>("Services/LoggingService", "local");

            // Configure AWS services if needed
            if (authService == "aws")
            {
                // Configure AWS authentication
                var cognitoClientId = configuration.GetValue<string>("Authentication/Cognito/LocalClientId", "");
                var cognitoAppRunnerClientId = configuration.GetValue<string>("Authentication/Cognito/AppRunnerClientId", "");
                var cognitoMetadataAddress = configuration.GetValue<string>("Authentication/Cognito/MetadataAddress", "");
                var cognitoDomain = configuration.GetValue<string>("Authentication/Cognito/CognitoDomain", "");

                // Add AWS authentication services
            }

            if (fileService == "aws")
            {
                // Configure AWS file services
                var bucketName = configuration.GetValue<string>("Files/BucketName", "");
                var cloudFrontDomain = configuration.GetValue<string>("Files/CloudFrontDomain", "");

                // Add AWS file services
            }

            // Add other services as needed
        }
    }

    public class ConfigurationManager
    {
        public static IConfiguration Configuration { get; set; }
    }
}