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

// Utilise les polices du système pour les rapports multilingues.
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

var databaseProvider = builder.Configuration["Database:Provider"] ?? "SqlServer";
var identityBuilder = builder.Services.AddIdentity<ApplicationUser, IdentityRole>();
switch (databaseProvider.Trim().ToLowerInvariant())
{
    case "sqlserver":
        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
        identityBuilder.AddEntityFrameworkStores<AppDbContext>();
        break;
    case "postgresql":
        builder.Services.AddDbContext<PostgreSqlAppDbContext>(options =>
            options.UseNpgsql(builder.Configuration.GetConnectionString("PostgreSql")));
        builder.Services.AddScoped<AppDbContext>(services => services.GetRequiredService<PostgreSqlAppDbContext>());
        builder.Services.AddDataProtection()
            .SetApplicationName("Sleeptrack")
            .PersistKeysToDbContext<PostgreSqlAppDbContext>();
        identityBuilder.AddEntityFrameworkStores<PostgreSqlAppDbContext>();
        break;
    default:
        throw new InvalidOperationException($"Database provider '{databaseProvider}' is not supported. Use SqlServer or PostgreSQL.");
}
identityBuilder.AddDefaultTokenProviders();

builder.Services.AddIdentityServer(options =>
    {
        options.UserInteraction.LoginUrl = "/login";
        if (!string.IsNullOrWhiteSpace(keysPath))
            options.KeyManagement.KeyPath = Path.Combine(keysPath, "identityserver");
    })
    .AddInMemoryIdentityResources(IdentityServerConfiguration.IdentityResources)
    .AddInMemoryApiScopes(IdentityServerConfiguration.ApiScopes)
    .AddInMemoryApiResources(IdentityServerConfiguration.ApiResources)
    .AddInMemoryClients(IdentityServerConfiguration.GetClients(identityAuthority))
    .AddAspNetIdentity<ApplicationUser>();

var authentication = builder.Services.AddAuthentication();
var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    authentication.AddGoogle(options =>
    {
        options.SignInScheme = IdentityConstants.ExternalScheme;
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        options.UsePkce = true;
        options.SaveTokens = false;
        options.Events.OnCreatingTicket = context =>
        {
            if (!context.User.TryGetProperty("email_verified", out var verifiedEmail) ||
                verifiedEmail.ValueKind != System.Text.Json.JsonValueKind.True)
                throw new InvalidOperationException("Google did not confirm the email address.");
            return Task.CompletedTask;
        };
        options.Events.OnRemoteFailure = context =>
        {
            context.HandleResponse();
            const string login = "/login?googleError=true";
            var destination = context.Properties?.Items.TryGetValue("returnUrl", out var returnUrl) == true
                && !string.IsNullOrEmpty(returnUrl)
                ? Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(login, "returnUrl", returnUrl) : login;
            context.Response.Redirect(destination);
            return Task.CompletedTask;
        };
    });
}

authentication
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
if (builder.Environment.IsProduction() && identityAuthority.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.Configure<CookiePolicyOptions>(options =>
        options.Secure = CookieSecurePolicy.Always);
}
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

// En développement, les envois de rapports sont journalisés si SMTP est absent.
builder.Services.AddScoped<IPaymentService, StripePaymentService>();

// US-63 — résumé narratif. Avec une clé, on appelle le service externe ; sans clé, un
// repli local compose la phrase à partir des scores, en l'annonçant explicitement.
builder.Services.AddHttpClient();
var aiConfigured = !string.IsNullOrWhiteSpace(builder.Configuration["Ai:Endpoint"])
                   || !string.IsNullOrWhiteSpace(builder.Configuration["Ai:ApiKey"]);

builder.Services.AddScoped<LocalAiSummaryService>();
builder.Services.AddScoped<HttpAiSummaryService>();

builder.Services.AddScoped<IAiSummaryService>(services =>
{
    var local = services.GetRequiredService<LocalAiSummaryService>();
    if (!aiConfigured) return local;

    return new FallbackAiSummaryService(
        services.GetRequiredService<HttpAiSummaryService>(),
        local,
        services.GetRequiredService<ILogger<FallbackAiSummaryService>>());
});

builder.Services.AddScoped<IMessageService, MessageService>();
builder.Services.AddScoped<IMemberSleepContext, MemberSleepContext>();
builder.Services.AddScoped<IChatAssistantService>(services =>
    string.IsNullOrWhiteSpace(builder.Configuration["Ai:Endpoint"])
        ? new UnavailableChatAssistantService(services.GetRequiredService<IStringLocalizer<SharedResource>>())
        : new HttpChatAssistantService(
            services.GetRequiredService<IHttpClientFactory>(),
            services.GetRequiredService<IConfiguration>(),
            services.GetRequiredService<ILogger<HttpChatAssistantService>>()));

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

if (app.Configuration["VERCEL"] == "1")
{
    var publicScheme = new Uri(identityAuthority).Scheme;
    app.Use((context, next) =>
    {
        context.Request.Scheme = publicScheme;
        return next(context);
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseCookiePolicy();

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
app.MapHub<DashboardHub>("/hubs/dashboard", options => options.CloseOnAuthenticationExpiration = true)
    .RequireAuthorization(policy => policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser());
app.MapHub<DashboardHub>("/tableau-de-bord/actualisations", options => options.CloseOnAuthenticationExpiration = true)
    .Add(endpoint =>
    {
        var handleRequest = endpoint.RequestDelegate!;
        endpoint.RequestDelegate = context =>
        {
            var origin = context.Request.Headers.Origin;
            var requestOrigin = $"{context.Request.Scheme}://{context.Request.Host}";
            if (origin.Count != 0 && !string.Equals(origin.ToString(), requestOrigin, StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }

            return handleRequest(context);
        };
    });
app.MapHub<MessagingHub>("/hubs/messaging");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


await using (var scope = app.Services.CreateAsyncScope())
{
    if (app.Configuration.GetValue<bool>("Database:ApplyMigrations"))
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    await IdentitySeed.RunAsync(scope.ServiceProvider);
}

app.Run();
