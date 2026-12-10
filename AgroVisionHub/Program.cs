using System.Globalization;
using System.Security.Cryptography.X509Certificates;
using System.Threading.RateLimiting;
using AgroVisionHub.Data;
using AgroVisionHub.Identity;
using AgroVisionHub.Services.Email;
using AgroVisionHub.Services.Agriculture;
using AgroVisionHub.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddLocalization();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "A connection string 'DefaultConnection' must be configured.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (builder.Environment.IsDevelopment())
    {
        options.UseSqlite(connectionString);
    }
    else
    {
        options.UseSqlServer(connectionString);
    }
});

var dataProtectionBuilder = builder.Services.AddDataProtection()
    .SetApplicationName("AgroVisionHub");

var dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
var dataProtectionCertificatePath = builder.Configuration["DataProtection:CertificatePath"];
if (!builder.Environment.IsDevelopment()
    && (string.IsNullOrWhiteSpace(dataProtectionKeysPath)
        || string.IsNullOrWhiteSpace(dataProtectionCertificatePath)))
{
    throw new InvalidOperationException(
        "Configure DataProtection:KeysPath e DataProtection:CertificatePath para persistir e proteger as chaves fora do ambiente de desenvolvimento.");
}

if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    dataProtectionBuilder.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
}

if (!string.IsNullOrWhiteSpace(dataProtectionCertificatePath))
{
    var certificate = X509CertificateLoader.LoadPkcs12FromFile(
        dataProtectionCertificatePath,
        builder.Configuration["DataProtection:CertificatePassword"],
        X509KeyStorageFlags.EphemeralKeySet);
    var now = DateTime.UtcNow;
    if (!certificate.HasPrivateKey
        || now < certificate.NotBefore.ToUniversalTime()
        || now > certificate.NotAfter.ToUniversalTime())
    {
        throw new InvalidOperationException(
            "O certificado de Data Protection precisa estar vigente e possuir chave privada.");
    }

    dataProtectionBuilder.ProtectKeysWithCertificate(certificate);

    var previousCertificates = builder.Configuration
        .GetSection("DataProtection:DecryptionCertificates")
        .GetChildren()
        .Select(section =>
        {
            var path = section["Path"]
                ?? throw new InvalidOperationException(
                    "Cada certificado anterior de Data Protection precisa de um caminho.");
            var previousCertificate = X509CertificateLoader.LoadPkcs12FromFile(
                path,
                section["Password"],
                X509KeyStorageFlags.EphemeralKeySet);
            if (!previousCertificate.HasPrivateKey)
            {
                throw new InvalidOperationException(
                    "Certificados anteriores de Data Protection precisam conter chave privada.");
            }

            return previousCertificate;
        })
        .ToArray();
    if (previousCertificates.Length > 0)
    {
        dataProtectionBuilder.UnprotectKeysWithAnyCertificate(
            [certificate, .. previousCertificates]);
    }
}

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = false;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Password.RequiredLength = builder.Environment.IsDevelopment() ? 4 : 12;
        options.Password.RequireDigit = builder.Environment.IsDevelopment() ? false : true;
        options.Password.RequireLowercase = builder.Environment.IsDevelopment() ? false : true;
        options.Password.RequireUppercase = builder.Environment.IsDevelopment() ? false : true;
        options.Password.RequireNonAlphanumeric = builder.Environment.IsDevelopment() ? false : true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = builder.Environment.IsDevelopment()
        ? "AgroVisionHub.Auth"
        : "__Host-AgroVisionHub.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.LoginPath = "/Auth/Login";
    options.AccessDeniedPath = "/Auth/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email:Smtp"));
builder.Services.AddTransient<IEmailService, SmtpEmailService>();
builder.Services.AddScoped<IRelationshipDependencyChecker, RelationshipDependencyChecker>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<AgriculturalOperationService>();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth-login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(5),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("auth-registration", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("auth-recovery", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await dbContext.Database.EnsureCreatedAsync();

    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    const string demoEmail = "pf@gmail.com";
    var demoUser = await userManager.FindByEmailAsync(demoEmail);
    if (demoUser is null)
    {
        demoUser = new ApplicationUser
        {
            FullName = "Produtor Fazenda Modelo",
            Email = demoEmail,
            UserName = demoEmail,
            EmailConfirmed = true,
            TwoFactorEnabled = false
        };
        var created = await userManager.CreateAsync(demoUser, "1234");
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(string.Join("; ", created.Errors.Select(error => error.Description)));
        }
    }
    else
    {
        await userManager.RemovePasswordAsync(demoUser);
        await userManager.AddPasswordAsync(demoUser, "1234");
    }

    await DevelopmentDemoDataSeeder.SeedAsync(dbContext, demoUser.Id);
}

var supportedCultures = new[] { new CultureInfo("pt-BR"), new CultureInfo("en-US") };
var supportedUICultures = new[] { new CultureInfo("pt-BR") };
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("pt-BR"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedUICultures
});

app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(self)";
        return Task.CompletedTask;
    });

    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
