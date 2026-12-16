var builder = WebApplication.CreateBuilder(args);
// HARIA-WEB: CONFIGURATION BASE
builder.Configuration.Sources.Insert(0, new Microsoft.Extensions.Configuration.Json.JsonConfigurationSource { Path = "appsettings.Haria.json", Optional = false, ReloadOnChange = true, FileProvider = builder.Environment.ContentRootFileProvider });

// Add services to the container.
builder.Services.AddControllersWithViews();
// HARIA-WEB: LOCALIZATION SERVICES
CarGo.Web.Utils.Localization.HariaWebLocalization.AddHariaWebLocalization(builder.Services, builder.Configuration);
// HARIA-WEB: USER SESSION SERVICES
CarGo.Web.Utils.Security.HariaWebClassSession.AddHariaWebClassSession(builder.Services);
// HARIA-WEB: SECURITY BEGIN

CarGo.Web.Configuration.HariaApplicationRegistration.AddHariaApplication(builder.Services, builder.Configuration, builder.Environment);

for (int i = builder.Services.Count - 1; i >= 0; i--)
    if (builder.Services[i].ServiceType == typeof(CarGo.Application.UseCases.Reserva.ReservaUseCase)
     || builder.Services[i].ServiceType == typeof(CarGo.Application.UseCases.Pago.PagoUseCase))
        builder.Services.RemoveAt(i);

// Servicios externos (pasarela de pago simulada) registrados UNA sola vez para toda la aplicación
CarGo.Infrastructure.Utils.Generated.ExternalUtilsServiceCollectionExtensions.AddHariaExternalUtils(builder.Services, builder.Configuration);

// Los casos de uso reciben también IUnitOfWorkUtils para poder usar la pasarela
builder.Services.AddScoped(sp =>
    new CarGo.Application.UseCases.Reserva.ReservaUseCase(
        sp.GetRequiredService<CarGo.Application.Abstractions.IUnitOfWorkFactory>().Create(),
        sp.GetRequiredService<CarGo.Application.Abstractions.IUnitOfWorkUtils>()));
builder.Services.AddScoped(sp =>
    new CarGo.Application.UseCases.Pago.PagoUseCase(
        sp.GetRequiredService<CarGo.Application.Abstractions.IUnitOfWorkFactory>().Create(),
        sp.GetRequiredService<CarGo.Application.Abstractions.IUnitOfWorkUtils>()));

// (Aquí había una segunda llamada a AddHariaApplication: construía otra SessionFactory
// y volvía a registrar los casos de uso, anulando las dos líneas de arriba. Se ha quitado.)
builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(cookie =>
    {
        cookie.LoginPath = "/Account/Login";
        cookie.AccessDeniedPath = "/Account/AccessDenied";
        cookie.Cookie.HttpOnly = true;
        cookie.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        cookie.Cookie.SameSite = SameSiteMode.Lax;
        cookie.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();
// HARIA-WEB: SECURITY END

var app = builder.Build();
// HARIA-WEB: LOCALIZATION MIDDLEWARE
app.UseRequestLocalization();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
// HARIA-WEB: USER SESSION MIDDLEWARE
app.UseSession();
app.UseRouting();

// HARIA-WEB: SECURITY MIDDLEWARE BEGIN
app.UseAuthentication();
// HARIA-WEB: SECURITY MIDDLEWARE END
app.UseAuthorization();

var uploadsRoot = Path.Combine(app.Environment.ContentRootPath, "uploads");
Directory.CreateDirectory(uploadsRoot);

app.UseStaticFiles();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadsRoot),
    RequestPath = "/uploads"
});

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    var rawConn = app.Configuration.GetConnectionString("DbConnection");
    if (!string.IsNullOrWhiteSpace(rawConn))
    {
        var dbPath = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "../InitializeDB/CarGo.db"));
        var cfg = new NHibernate.Cfg.Configuration();
        cfg.SetProperty("connection.provider", "NHibernate.Connection.DriverConnectionProvider");
        cfg.SetProperty("dialect", "NHibernate.Dialect.SQLiteDialect");
        cfg.SetProperty("connection.driver_class", "NHibernate.Driver.SQLite20Driver");
        cfg.SetProperty(NHibernate.Cfg.Environment.ConnectionString, $"Data Source={dbPath};Version=3;");
        cfg.AddAssembly(typeof(CarGo.Infrastructure.UnitOfWorkFactory).Assembly);
        new NHibernate.Tool.hbm2ddl.SchemaUpdate(cfg).Execute(false, true);
    }
}

app.Run();
