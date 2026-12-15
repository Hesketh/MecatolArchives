using Hesketh.MecatolArchives.API.Auth;
using Hesketh.MecatolArchives.API.Helpers;
using Hesketh.MecatolArchives.DB;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.CustomSchemaIds(x =>
{
    // Could do with something more generic if this becomes an issue in the future
    // But this is because two Models used in the API have the same name
    // So this quick work around appends .Post to any models in the Post namespace
    if (x.FullName!.EndsWith($"Post.{x.Name}")) return $"Post.{x.Name}";
    if (x.FullName!.EndsWith($"Put.{x.Name}")) return $"Put.{x.Name}";
    return x.Name;
}));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(builder.Configuration.GetEntraSection());
builder.Services.AddAuthorization(options => options.AddPolicy(AuthPolicies.Admin, policy => policy
    .RequireAuthenticatedUser()
    .RequireRole(AuthPolicies.AdminRole)));

var databaseMode = builder.Configuration.GetValue<string>("DatabaseMode");
if (databaseMode == "memory")
{
    builder.Services.AddDbContext<MecatolArchivesDbContext>(options
        => options.UseInMemoryDatabase(nameof(MecatolArchivesDbContext)));
}
else if (databaseMode == "sqlite")
{
    builder.Services.AddDbContext<MecatolArchivesDbContext>(options
        => options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection"), b =>
        {
            b.MigrationsAssembly("DB.Migrations.Sqlite");
        }));
}
else if (databaseMode == "mssql")
{
    builder.Services.AddDbContext<MecatolArchivesDbContext>(options
        => options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"), b =>
        {
            b.MigrationsAssembly("DB.Migrations.Mssql");
        }));
}
else
{
    throw new InvalidOperationException(
        $"DatabaseMode must be set to memory, sqlite or mssql, but it is '{databaseMode}'. See README.md");
}

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (app.Configuration.GetValue("Https", false))
    app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MecatolArchivesDbContext>();
    if (db.Database.IsRelational() && !db.Database.IsInMemory())
    {
        await db.Database.MigrateAsync();
    }
    #if DEBUG
    else if (db.Database.IsInMemory())
    {
        await DevelopmentDataSeedingHelper.Seed(db);
    }
    #endif
}

app.Run();