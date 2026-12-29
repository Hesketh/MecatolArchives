using Hesketh.MecatolArchives.API.Client.Extensions;
using Hesketh.MecatolArchives.Website.Auth;
using Hesketh.MecatolArchives.Website.Components;
using Hesketh.MecatolArchives.Website.Helpers;
using Hesketh.MecatolArchives.Website.Services;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddMudServices();
builder.Services.AddTransient<IPreferenceStore, LocalStoragePreferenceStore>();
builder.Services.AddScoped<BeforeLogin>();
builder.Services.AddTransient<CompanionCatalogueLoader>();
builder.Services.AddSingleton<SharedCompanions>();
builder.Services.AddSingleton<TvDisplays>();

var apiUrl = builder.Configuration.GetValue<string>("APIUrl");
if (string.IsNullOrEmpty(apiUrl))
    throw new InvalidOperationException("No APIUrl was specified");
builder.Services.AddEntraAuthentication(builder.Configuration);
builder.Services.AddClients(new Uri(apiUrl));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", true);
    app.UseHsts();
}

if (app.Configuration.GetValue("Https", false))
    app.UseHttpsRedirection();

app.MapStaticAssets();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapAuthenticationEndpoints();
app.MapFactionIcons();
app.MapFactionReferenceCards();
app.MapTileImages();
app.MapPlayImages();
app.MapStrategyCardCues();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();