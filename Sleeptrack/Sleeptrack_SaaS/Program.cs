using Microsoft.AspNetCore.Cors.Infrastructure;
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

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews()
    .AddSleeptrackMvcLocalization();
builder.Services.AddSleeptrackLocalization();
builder.Services.AddHttpContextAccessor();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "SleepTrack API", Version = "v1" });
    options.DocInclusionPredicate((_, action) => action.RelativePath?.StartsWith("api/") == true);
    options.AddSecurityDefinition("identity", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Cookie,
        Name = ".AspNetCore.Identity.Application"
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("identity", document)] = []
    });
    options.OperationFilter<AntiforgeryHeaderFilter>();
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();
var smtpConfigured = !string.IsNullOrWhiteSpace(builder.Configuration["Email:SmtpHost"])
    && !string.IsNullOrWhiteSpace(builder.Configuration["Email:From"]);
builder.Services.AddScoped<IAccountEmailSender>(services =>
    builder.Environment.IsDevelopment() && !smtpConfigured
        ? new DevelopmentAccountEmailSender(services.GetRequiredService<ILogger<DevelopmentAccountEmailSender>>())
        : new SmtpAccountEmailSender(services.GetRequiredService<IConfiguration>()));
builder.Services.Configure<IdentityOptions>(options =>
{
    options.SignIn.RequireConfirmedEmail = true;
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

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseSleeptrackLocalization();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger(options => options.PreSerializeFilters.Add((document, request) =>
    {
        var localizer = request.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();
        document.Info.Description = localizer["Api.Documentation"];
    }));
    app.UseSwaggerUI(options => options.SwaggerEndpoint("./v1/swagger.json", "SleepTrack API v1"));
}

app.UseRouting();

app.UseAuthentication();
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
