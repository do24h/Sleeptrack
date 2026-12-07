using System.Net;
using Duende.IdentityModel;
using Duende.IdentityServer.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.OpenApi;
using Sleeptrack_SaaS;
using Sleeptrack_SaaS.Controllers.Api;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Hubs;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Services;
using Sleeptrack_SaaS.Security;

// US-39 — QuestPDF lève une exception au premier rendu si la licence n'est pas
// déclarée. Community est gratuite pour un projet de cette taille.
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

// Depuis QuestPDF 2026.9.0, trois défauts ont changé : les polices du système ne
// sont plus utilisées, et une police ou un glyphe manquant arrête la génération au
// lieu d'être remplacé en silence. On rétablit l'ancien comportement, parce que le
// PDF doit sortir en neuf langues et qu'on s'appuie sur les polices de Windows.
//
// La bibliothèque recommande plutôt d'embarquer ses propres fichiers de police dans
// le projet : le rendu est alors identique sur toutes les machines. C'est la bonne
// solution à terme, mais elle suppose de choisir et de livrer des polices couvrant
// l'arabe, le japonais, le chinois et le devanagari.
QuestPDF.Settings.UseSystemFonts = true;
QuestPDF.Settings.ThrowOnMissingFontFamilies = false;
QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;

var builder = WebApplication.CreateBuilder(args);
var identityAuthority = builder.Configuration["IdentityServer:Authority"];
if (string.IsNullOrWhiteSpace(identityAuthority))
{
    identityAuthority = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("IntegrationTests")
        ? "https://localhost:7036"
        : throw new InvalidOperationException("Configure IdentityServer:Authority with the public HTTPS origin.");
}
identityAuthority = new Uri(identityAuthority, UriKind.Absolute).GetLeftPart(UriPartial.Authority).TrimEnd('/');

builder.Services.AddControllersWithViews()
    .AddSleeptrackMvcLocalization();
builder.Services.AddSleeptrackLocalization();
builder.Services.AddHttpContextAccessor();

var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(keysPath))
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath));

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "SleepTrack API", Version = "v1" });
    options.DocInclusionPredicate((_, action) => action.RelativePath?.StartsWith("api/") == true);
    options.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.OAuth2,
        Flows = new OpenApiOAuthFlows
        {
            AuthorizationCode = new OpenApiOAuthFlow
            {
                AuthorizationUrl = new Uri($"{identityAuthority}/connect/authorize"),
                TokenUrl = new Uri($"{identityAuthority}/connect/token"),
                Scopes = new Dictionary<string, string> { [IdentityServerConfiguration.ApiScope] = "Sleeptrack API" }
            }
        }
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("oauth2", document)] = [IdentityServerConfiguration.ApiScope]
    });
    options.OperationFilter<AntiforgeryHeaderFilter>();
    options.OperationFilter<AnonymousApiSecurityFilter>();
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddIdentityServer(options => options.UserInteraction.LoginUrl = "/login")
    .AddInMemoryIdentityResources(IdentityServerConfiguration.IdentityResources)
    .AddInMemoryApiScopes(IdentityServerConfiguration.ApiScopes)
    .AddInMemoryApiResources(IdentityServerConfiguration.ApiResources)
    .AddInMemoryClients(IdentityServerConfiguration.GetClients(identityAuthority))
    .AddAspNetIdentity<ApplicationUser>();

builder.Services.AddAuthentication()
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.Authority = identityAuthority;
        options.Audience = IdentityServerConfiguration.ApiResource;
        options.RequireHttpsMetadata = true;
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken)
                    && context.HttpContext.Request.Path.StartsWithSegments("/hubs/dashboard"))
                    context.Token = accessToken;
                return Task.CompletedTask;
            }
        };
    });
var smtpConfigured = !string.IsNullOrWhiteSpace(builder.Configuration["Email:SmtpHost"])
    && !string.IsNullOrWhiteSpace(builder.Configuration["Email:From"]);
builder.Services.AddScoped<IAccountEmailSender>(services =>
    builder.Environment.IsDevelopment() && !smtpConfigured
        ? new DevelopmentAccountEmailSender(services.GetRequiredService<ILogger<DevelopmentAccountEmailSender>>())
        : new SmtpAccountEmailSender(services.GetRequiredService<IConfiguration>()));
builder.Services.AddHostedService<ScheduledAccountDeletionService>();
builder.Services.Configure<IdentityOptions>(options =>
{
    options.SignIn.RequireConfirmedEmail = true;
    options.ClaimsIdentity.RoleClaimType = JwtClaimTypes.Role;
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
});
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/access-denied";
});
builder.Services.AddOptions<MvcOptions>().Configure<IStringLocalizer<SharedResource>>((options, localizer) =>
{
    var messages = options.ModelBindingMessageProvider;
    messages.SetAttemptedValueIsInvalidAccessor((_, _) => localizer["Nights.InvalidValue"]);
    messages.SetUnknownValueIsInvalidAccessor(_ => localizer["Nights.InvalidValue"]);
    messages.SetValueMustBeANumberAccessor(_ => localizer["Nights.InvalidValue"]);
});

builder.Services.AddScoped<IHabitService, HabitService>();
builder.Services.AddScoped<SleepJournalService>();
builder.Services.AddScoped<IUserClock, UserClock>();
builder.Services.AddScoped<ICurrentUser, IdentityCurrentUser>();
builder.Services.AddScoped<IScoreService, ScoreService>();
builder.Services.AddScoped<ScoreUpdatePublisher>();
builder.Services.AddSignalR();
builder.Services.AddScoped<ICreditService, CreditService>();
builder.Services.AddScoped<IReportService, ReportService>();

// US-39 / US-40 — génération du PDF et envoi par courriel.
// Même règle que pour les courriels de compte : sans SMTP configuré, on écrit dans
// le journal en développement plutôt que d'échouer.
// US-43 — paiement. Une seule implémentation : sans clé configurée, EstConfigure est
// faux et le contrôleur retombe de lui-même sur l'écran simulé.
builder.Services.AddScoped<IPaymentService, StripePaymentService>();

// US-63 — résumé narratif. Avec une clé, on appelle le service externe ; sans clé, un
// repli local compose la phrase à partir des scores, en l'annonçant explicitement.
builder.Services.AddHttpClient();
builder.Services.AddScoped<IAiSummaryService>(services =>
    string.IsNullOrWhiteSpace(builder.Configuration["Ai:ApiKey"])
        ? new LocalAiSummaryService(services.GetRequiredService<IStringLocalizer<SharedResource>>())
        : new HttpAiSummaryService(
            services.GetRequiredService<IHttpClientFactory>(),
            services.GetRequiredService<IConfiguration>(),
            services.GetRequiredService<ILogger<HttpAiSummaryService>>()));

builder.Services.AddScoped<IReportPdfService, ReportPdfService>();
builder.Services.AddScoped<IReportMailer>(services =>
    builder.Environment.IsDevelopment() && !smtpConfigured
        ? new DevelopmentReportMailer(services.GetRequiredService<ILogger<DevelopmentReportMailer>>())
        : new SmtpReportMailer(services.GetRequiredService<IConfiguration>(),
            services.GetRequiredService<ILogger<SmtpReportMailer>>()));

builder.Services.AddSingleton<EquipmentPhotos>();
builder.Services.AddSingleton<ArticlePhotos>();

var app = builder.Build();

var knownProxy = app.Configuration["ReverseProxy:KnownProxy"];
if (!string.IsNullOrWhiteSpace(knownProxy))
{
    var forwardedHeaders = new ForwardedHeadersOptions
    {
        ForwardedHeaders = ForwardedHeaders.XForwardedFor
            | ForwardedHeaders.XForwardedProto
            | ForwardedHeaders.XForwardedHost
    };
    forwardedHeaders.KnownProxies.Add(IPAddress.Parse(knownProxy));
    app.UseForwardedHeaders(forwardedHeaders);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseSleeptrackLocalization();

app.UseSleeptrackCurrency();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger(options => options.PreSerializeFilters.Add((document, request) =>
    {
        var localizer = request.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();
        document.Info.Description = localizer["Api.Documentation"];
    }));
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("./v1/swagger.json", "SleepTrack API v1");
        options.OAuthClientId(IdentityServerConfiguration.SwaggerClientId);
        options.OAuthUsePkce();
        options.OAuthScopes(IdentityServerConfiguration.ApiScope);
    });
}

app.UseRouting();

app.UseIdentityServer();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllers();
app.MapHub<DashboardHub>("/hubs/dashboard", options => options.CloseOnAuthenticationExpiration = true);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


await using (var scope = app.Services.CreateAsyncScope())
{
    await IdentitySeed.RunAsync(scope.ServiceProvider);
}

app.Run();
