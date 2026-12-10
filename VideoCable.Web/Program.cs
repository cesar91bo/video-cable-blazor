using VideoCable.Web.Components;
using Microsoft.EntityFrameworkCore;
using VideoCable.Infrastructure.Data;
using VideoCable.Infrastructure.Data.Seed;
using VideoCable.Infrastructure.Services;
using VideoCable.Infrastructure.Services.Arca;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
var proteccion = builder.Services.AddDataProtection()
    .SetApplicationName("VideoCable.ARCA")
    .PersistKeysToFileSystem(new DirectoryInfo(builder.Configuration["Arca:DirectorioClaves"]
        ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "DataProtectionKeys")));
if (OperatingSystem.IsWindows()) proteccion.ProtectKeysWithDpapi();

builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHttpClient();
builder.Services.AddHttpClient("Arca", client => client.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddScoped<ArcaSecretos>();
builder.Services.AddScoped<ArcaWsfeClient>();

builder.Services.AddScoped<ArcaCertificadoService>();
builder.Services.AddScoped<ArcaAuthService>();
builder.Services.AddScoped<ArcaFacturaService>();
builder.Services.AddScoped<CobranzaService>();
builder.Services.AddScoped<CajaDiariaService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DatabaseSeeder.SeedAsync(context);
    await scope.ServiceProvider.GetRequiredService<ArcaSecretos>().MigrarLegadosAsync();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
