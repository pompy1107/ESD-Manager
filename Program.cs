using ESD.Manager.Components;
using ESD.Manager.Gate;
using ESD.Manager.Data;
using ESD.Manager.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);


// 🔥 Enable console + debug logging (altfel nu vezi mesajele din BackgroundService)
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

//
// ======================================================
// 🔹 SERVICES (Dependency Injection)
// ======================================================
//

// Blazor Server
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        options.DetailedErrors = true;
    });


// -------------------------
// DATABASE
// -------------------------
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));


// -------------------------
// APP SERVICES
// -------------------------
builder.Services.AddScoped<UserService>();       // 🔥 Users page
builder.Services.AddScoped<GateSyncService>();   // 🔥 Sync users → gates
builder.Services.AddScoped<AccessLogService>();
builder.Services.AddScoped<LdapSyncService>();
builder.Services.AddScoped<BadgeEnrollmentService>();
builder.Services.AddHostedService<BadgeCatcherService>();
builder.Services.AddHostedService<LdapAutoSyncWorker>();


// -------------------------
// HTTP → Gates
// -------------------------
builder.Services.AddHttpClient<GateClient>();    // 🔥 GateClient needs HttpClient



//
// ======================================================
// 🔹 BUILD
// ======================================================
//

var app = builder.Build();


//
// ======================================================
// 🔹 MIDDLEWARE
// ======================================================
//

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();


//
// ======================================================
// 🔹 ROUTING
// ======================================================
//

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();


//
// ======================================================
// 🔹 RUN
// ======================================================
//

app.Run();
