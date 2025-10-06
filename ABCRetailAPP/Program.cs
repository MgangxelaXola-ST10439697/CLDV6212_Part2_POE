using ABCRetailAPP.Services;
using Microsoft.AspNetCore.Http.Features;
using System.Globalization;


         var builder = WebApplication.CreateBuilder(args);

            // -------------------------------
            // MVC Controllers + Views
           
            builder.Services.AddControllersWithViews();

            // -------------------------------
            // Typed HttpClient for Azure Functions
            // -------------------------------
            builder.Services.AddHttpClient("Functions", (sp, client) =>
            {
                var cfg = sp.GetRequiredService<IConfiguration>();
                var baseUrl = cfg["Functions:BaseUrl"]
                              ?? throw new InvalidOperationException("Missing Functions:BaseUrl in configuration.");

                client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/api/");
                client.Timeout = TimeSpan.FromSeconds(100);
            });

            // -------------------------------
            // Use the typed client (replace IAzureStorageService everywhere)
            // -------------------------------
            builder.Services.AddScoped<IFunctionsApi, FunctionsApiClient>();

            // -------------------------------
            // Multipart Uploads (e.g., images/proofs)
            // -------------------------------
            builder.Services.Configure<FormOptions>(o =>
            {
                o.MultipartBodyLengthLimit = 50 * 1024 * 1024; // 50 MB
            });

            // -------------------------------
            // Logging
            // -------------------------------
            builder.Services.AddLogging();

            var app = builder.Build();

            // -------------------------------
            // Set default culture (fixes decimal issues)
            // -------------------------------
            var culture = new CultureInfo("en-US");
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;

            // -------------------------------
            // Middleware Pipeline
            // -------------------------------
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthorization();

            // -------------------------------
            // Route Mapping
            // -------------------------------
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        
    