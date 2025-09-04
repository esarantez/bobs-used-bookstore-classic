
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
using System.Data.Entity.SqlServer;
using Newtonsoft.Json;
using Bookstore.Data;
using Microsoft.AspNetCore.Mvc.NewtonsoftJson;

namespace Bookstore
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Configure Entity Framework database connection
            var connectionString = builder.Configuration.GetConnectionString("BookstoreDatabaseConnection");
            System.Data.Entity.Database.SetInitializer(new System.Data.Entity.CreateDatabaseIfNotExists<Bookstore.Data.ApplicationDbContext>());
            builder.Services.AddScoped<Bookstore.Data.ApplicationDbContext>(_ => new Bookstore.Data.ApplicationDbContext(connectionString));

            // Store configuration in static ConfigurationManager
            ConfigurationManager.Configuration = builder.Configuration;

            // Add services to the container (formerly ConfigureServices)
            builder.Services.AddControllersWithViews()
                .AddNewtonsoftJson(options =>
                {
                    options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                });

            // Register areas
            builder.Services.AddMvc().AddControllersAsServices();

            // Add bundling and optimization
            // Note: WebOptimizer needs to be added as a package or implemented differently
            // For now, this is commented out as the package doesn't exist
            // builder.Services.AddWebOptimizer(pipeline =>
            // {
            //     // Configure your bundles here if needed
            // });

            // Add logging
            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();

            // Add configuration from appsettings.json and environment variables
            builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
                .AddEnvironmentVariables();

            // Configure app settings from Web.config
            builder.Services.Configure<AppSettings>(options =>
            {
                options.ClientValidationEnabled = bool.Parse(builder.Configuration["ClientValidationEnabled"] ?? "true");
                options.Environment = builder.Configuration["Environment"] ?? "Development";
                options.ServicesAuthentication = builder.Configuration["Services/Authentication"] ?? "local";
                options.ServicesDatabase = builder.Configuration["Services/Database"] ?? "local";
                options.ServicesFileService = builder.Configuration["Services/FileService"] ?? "local";
                options.ServicesImageValidationService = builder.Configuration["Services/ImageValidationService"] ?? "local";
                options.ServicesLoggingService = builder.Configuration["Services/LoggingService"] ?? "local";
                options.AuthenticationCognitoLocalClientId = builder.Configuration["Authentication/Cognito/LocalClientId"];
                options.AuthenticationCognitoAppRunnerClientId = builder.Configuration["Authentication/Cognito/AppRunnerClientId"];
                options.AuthenticationCognitoMetadataAddress = builder.Configuration["Authentication/Cognito/MetadataAddress"];
                options.AuthenticationCognitoCognitoDomain = builder.Configuration["Authentication/Cognito/CognitoDomain"];
                options.FilesBucketName = builder.Configuration["Files/BucketName"];
                options.FilesCloudFrontDomain = builder.Configuration["Files/CloudFrontDomain"];
            });

            var app = builder.Build();

            // Configure the HTTP request pipeline (formerly Configure method)
            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            // Register global error handler
            app.Use(async (context, next) =>
            {
                try
                {
                    await next(context);
                }
                catch (Exception ex)
                {
                    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
                    logger.LogError(ex, "An unhandled exception occurred");
                    throw;
                }
            });

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            // app.UseWebOptimizer(); // Commented out as the package doesn't exist

            app.UseRouting();

            app.UseAuthorization();

            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }

    public class ConfigurationManager
    {
        public static IConfiguration Configuration { get; set; }
    }

    public class AppSettings
    {
        public bool ClientValidationEnabled { get; set; } = true;
        public string Environment { get; set; } = "Development";
        public string ServicesAuthentication { get; set; } = "local";
        public string ServicesDatabase { get; set; } = "local";
        public string ServicesFileService { get; set; } = "local";
        public string ServicesImageValidationService { get; set; } = "local";
        public string ServicesLoggingService { get; set; } = "local";
        public string AuthenticationCognitoLocalClientId { get; set; }
        public string AuthenticationCognitoAppRunnerClientId { get; set; }
        public string AuthenticationCognitoMetadataAddress { get; set; }
        public string AuthenticationCognitoCognitoDomain { get; set; }
        public string FilesBucketName { get; set; }
        public string FilesCloudFrontDomain { get; set; }
    }
}