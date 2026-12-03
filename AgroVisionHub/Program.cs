using System.Globalization;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Threading.RateLimiting;
using AgroVisionHub.Data;
using AgroVisionHub.Identity;
using AgroVisionHub.Models.Entities;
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
    options.Cookie.Name = "__Host-AgroVisionHub.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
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

    if (!await dbContext.Properties.AnyAsync(property => property.OwnerUserId == demoUser.Id))
    {
        var now = DateTimeOffset.UtcNow;
        var property = new Property
        {
            Name = "Fazenda Primavera",
            OwnerName = "Produtor Fazenda Modelo",
            City = "Rondonópolis",
            State = "MT",
            Country = "Brasil",
            TotalAreaHectares = 1248m,
            Latitude = -16.470000m,
            Longitude = -54.635000m,
            CreatedAt = now,
            OwnerUserId = demoUser.Id
        };
        dbContext.Properties.Add(property);
        await dbContext.SaveChangesAsync();

        string GeoJson(decimal lon1, decimal lat1, decimal lon2, decimal lat2) => JsonSerializer.Serialize(new
        {
            type = "Polygon",
            coordinates = new[]
            {
                new[]
                {
                    new[] { lon1, lat1 }, new[] { lon2, lat1 }, new[] { lon2, lat2 },
                    new[] { lon1, lat2 }, new[] { lon1, lat1 }
                }
            }
        });

        var fields = new[]
        {
            new Field { Name = "Talhão Norte", Code = "TN-01", Description = "Soja de primeira safra", AreaHectares = 280m, CropType = "Soja", SoilType = "Latossolo vermelho", PlantingDate = new DateOnly(2026,10,18), ExpectedHarvestDate = new DateOnly(2027,2,20), Latitude = -16.462000m, Longitude = -54.640000m, BoundaryCoordinates = GeoJson(-54.642m,-16.458m,-54.632m,-16.466m), CreatedAt = now, PropertyId = property.Id },
            new Field { Name = "Talhão Sul", Code = "TS-02", Description = "Milho safrinha", AreaHectares = 196m, CropType = "Milho", SoilType = "Latossolo vermelho", PlantingDate = new DateOnly(2027,1,22), ExpectedHarvestDate = new DateOnly(2027,7,10), Latitude = -16.478000m, Longitude = -54.638000m, BoundaryCoordinates = GeoJson(-54.641m,-16.468m,-54.628m,-16.482m), CreatedAt = now, PropertyId = property.Id },
            new Field { Name = "Talhão Algodão", Code = "TA-03", Description = "Algodão com irrigação suplementar", AreaHectares = 224m, CropType = "Algodão", SoilType = "Argissolo", PlantingDate = new DateOnly(2026,11,5), ExpectedHarvestDate = new DateOnly(2027,6,25), Latitude = -16.470500m, Longitude = -54.623000m, BoundaryCoordinates = GeoJson(-54.628m,-16.462m,-54.616m,-16.478m), CreatedAt = now, PropertyId = property.Id },
            new Field { Name = "Talhão Feijão", Code = "TF-04", Description = "Feijão irrigado", AreaHectares = 118m, CropType = "Feijão", SoilType = "Latossolo", PlantingDate = new DateOnly(2026,12,8), ExpectedHarvestDate = new DateOnly(2027,3,30), Latitude = -16.482000m, Longitude = -54.652000m, BoundaryCoordinates = GeoJson(-54.658m,-16.478m,-54.646m,-16.486m), CreatedAt = now, PropertyId = property.Id },
            new Field { Name = "Área de Reserva", Code = "AR-05", Description = "Reserva ambiental e corredor ecológico", AreaHectares = 430m, CropType = "Reserva", SoilType = "Misto", Latitude = -16.488000m, Longitude = -54.612000m, BoundaryCoordinates = GeoJson(-54.620m,-16.480m,-54.605m,-16.497m), CreatedAt = now, PropertyId = property.Id }
        };
        dbContext.Fields.AddRange(fields);

        var tractor = new Tractor { Name = "JD 6110J", Manufacturer = "John Deere", Model = "6110J", ManufacturingYear = 2023, SerialNumber = "JD6110-024", PropertyId = property.Id, CurrentHourMeter = 1248.5m, Status = EquipmentStatus.Active, Notes = "Operação em boas condições", CreatedAt = now };
        var tractorMaintenance = new Tractor { Name = "MF 6713", Manufacturer = "Massey Ferguson", Model = "6713", ManufacturingYear = 2021, SerialNumber = "MF6713-018", PropertyId = property.Id, CurrentHourMeter = 2876m, Status = EquipmentStatus.UnderMaintenance, Notes = "Revisão programada do sistema hidráulico", CreatedAt = now };
        var implement = new Implement { Name = "Pulverizador 2.400", Category = "Pulverização", Manufacturer = "Jacto", Model = "Uniport 3030", SerialNumber = "PUV-2400", PropertyId = property.Id, Status = EquipmentStatus.Active, Notes = "Barragem de 24 metros", CreatedAt = now };
        var drone = new Drone { Name = "DJI Agras T40", Manufacturer = "DJI", Model = "Agras T40", SerialNumber = "T40-001", Notes = "Drone disponível para vistoria", Status = EquipmentStatus.Active, PropertyId = property.Id, OwnerUserId = demoUser.Id, CreatedAt = now };
        dbContext.Tractors.AddRange(tractor, tractorMaintenance);
        dbContext.Implements.Add(implement);
        dbContext.Drones.Add(drone);

        var product = new AgriculturalProduct { Name = "Defensivo Cereais 500", Manufacturer = "Agro Defesa", Category = ProductCategory.CropProtection, UnitOfMeasure = "L", Description = "Insumo simulado para demonstração", ActiveIngredient = "Ingrediente ativo demonstrativo", CreatedAt = now, OwnerUserId = demoUser.Id };
        dbContext.AgriculturalProducts.Add(product);
        await dbContext.SaveChangesAsync();

        var lot = new StockLot { LotNumber = "LOTE-DEMO-2026", AvailableQuantity = 840m, MinimumQuantity = 180m, ExpiresOn = new DateOnly(2027, 8, 30), StorageLocation = "Depósito principal", CreatedAt = now, OwnerUserId = demoUser.Id, PropertyId = property.Id, ProductId = product.Id, RowVersion = new byte[8] };
        dbContext.StockLots.Add(lot);
        await dbContext.SaveChangesAsync();

        dbContext.FieldAlerts.AddRange(
            new FieldAlert { Title = "Possível estresse hídrico", Description = "Áreas com coloração irregular observadas no limite norte do talhão. Solicitar vistoria visual.", Category = FieldAlertCategory.WaterStressObservation, Severity = FieldAlertSeverity.High, Status = FieldAlertStatus.Assigned, ReportedAt = now.AddHours(-4), RowVersion = new byte[8], PropertyId = property.Id, FieldId = fields[0].Id, OwnerUserId = demoUser.Id },
            new FieldAlert { Title = "Manchas foliares observadas", Description = "Ocorrência localizada registrada no setor oeste. Necessita confirmação por drone.", Category = FieldAlertCategory.DiseaseObservation, Severity = FieldAlertSeverity.Medium, Status = FieldAlertStatus.Open, ReportedAt = now.AddHours(-2), RowVersion = new byte[8], PropertyId = property.Id, FieldId = fields[2].Id, OwnerUserId = demoUser.Id },
            new FieldAlert { Title = "Presença de lagartas", Description = "Insetos observados em baixa densidade na bordadura do talhão sul.", Category = FieldAlertCategory.PestObservation, Severity = FieldAlertSeverity.Low, Status = FieldAlertStatus.Open, ReportedAt = now.AddDays(-1), RowVersion = new byte[8], PropertyId = property.Id, FieldId = fields[1].Id, OwnerUserId = demoUser.Id }
        );
        await dbContext.SaveChangesAsync();

        var assignedAlert = await dbContext.FieldAlerts.FirstAsync(alert => alert.Title == "Possível estresse hídrico");
        dbContext.DroneAlertAssignments.Add(new DroneAlertAssignment
        {
            FieldAlertId = assignedAlert.Id,
            DroneId = drone.Id,
            PropertyId = property.Id,
            OwnerUserId = demoUser.Id,
            AssignedAt = now.AddHours(-3)
        });

        await dbContext.SaveChangesAsync();
    }
}

var supportedCultures = new[] { new CultureInfo("pt-BR"), new CultureInfo("en-US") };
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("pt-BR"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
});

app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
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
