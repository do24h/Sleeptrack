using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sleeptrack_SaaS.Areas.Public.Controllers;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Services;
using Xunit;

namespace Sleeptrack.Tests;

public sealed class CriticalFlowsTests : IDisposable
{
    private const string Email = "integration@example.test";
    private const string Password = "Integration164!";
    private static readonly string NightDate = DateTime.UtcNow.AddDays(-2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private readonly TestDatabase _database = new();
    private readonly TestEmailSender _email = new();
    private readonly WebApplicationFactory<AccountController> _factory;
    private readonly HttpClient _client;

    public CriticalFlowsTests()
    {
        _factory = new WebApplicationFactory<AccountController>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("IntegrationTests");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<AppDbContext>();
                services.AddScoped<AppDbContext>(_ => _database.CreateContext());
                services.RemoveAll<IAccountEmailSender>();
                services.AddSingleton<IAccountEmailSender>(_email);
            });
        });
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    [Fact]
    public async Task Inscription_confirme_le_courriel_et_permet_la_connexion()
    {
        await RegisterAsync();
        await using var db = _database.CreateContext();
        var user = await db.Users.SingleAsync(user => user.Email == Email);
        Assert.False(user.EmailConfirmed);
        Assert.NotNull(user.SensitiveDataConsentAt);

        using var unconfirmed = await LoginAsync();
        Assert.Equal(HttpStatusCode.OK, unconfirmed.StatusCode);

        await ConfirmAsync();
        await db.Entry(user).ReloadAsync();
        Assert.True(user.EmailConfirmed);
        using var login = await LoginAsync();
        AssertRedirect(login, "/tableau-de-bord");
    }

    [Fact]
    public async Task Saisie_enregistre_la_nuit_et_le_score_et_refuse_un_doublon()
    {
        await SignInNewMemberAsync();
        using var created = await SaveNightAsync();
        AssertRedirect(created, "/nuits");
        using var duplicate = await SaveNightAsync();
        Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);

        await using var db = _database.CreateContext();
        var night = await db.SleepEntries.SingleAsync();
        Assert.Equal(NightDate, night.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        Assert.Equal(8, night.QualityRating);
        var score = await db.SleepScores.SingleAsync();
        Assert.Equal(night.UserId, score.UserId);
        Assert.Equal(night.Date, score.Date);
        Assert.InRange(score.TotalScore, 1m, 100m);
    }

    [Fact]
    public async Task Credits_inscription_ajoute_dix_et_rapport_debite_un()
    {
        await SignInNewMemberAsync();
        using var created = await SaveNightAsync();
        AssertRedirect(created, "/nuits");

        using var report = await PostFormAsync("/reports", "/reports/generate", new()
        {
            ["Form.Start"] = NightDate,
            ["Form.End"] = NightDate
        });

        await using var db = _database.CreateContext();
        var savedReport = await db.Reports.SingleAsync();
        AssertRedirect(report, $"/reports/{savedReport.Id}");
        var entries = await db.CreditTransactions
            .Where(entry => entry.UserId == savedReport.UserId).ToListAsync();
        Assert.Equal(2, entries.Count);
        var grant = Assert.Single(entries, entry => entry.Type == CreditTransactionType.FreeGrant);
        Assert.Equal(10, grant.Amount);
        Assert.Equal(10, grant.Balance);
        var spend = Assert.Single(entries, entry => entry.Type == CreditTransactionType.Spend);
        Assert.Equal(-1, spend.Amount);
        Assert.Equal(9, spend.Balance);
    }

    [Fact]
    public async Task Credits_solde_nul_refuse_le_rapport_sans_debit()
    {
        await SignInNewMemberAsync();
        using var created = await SaveNightAsync();
        AssertRedirect(created, "/nuits");

        await using var db = _database.CreateContext();
        var user = await db.Users.SingleAsync(user => user.Email == Email);
        var grant = await db.CreditTransactions.SingleAsync(entry => entry.UserId == user.Id);
        db.CreditTransactions.Remove(grant);
        await db.SaveChangesAsync();
        Assert.True(await db.SleepScores.AnyAsync(score => score.UserId == user.Id));

        using var report = await PostFormAsync("/reports", "/reports/generate", new()
        {
            ["Form.Start"] = NightDate,
            ["Form.End"] = NightDate
        });

        AssertRedirect(report, "/reports");
        Assert.Contains("insufficient=true", report.Headers.Location!.OriginalString, StringComparison.OrdinalIgnoreCase);
        Assert.False(await db.Reports.AnyAsync(entry => entry.UserId == user.Id));
        Assert.False(await db.CreditTransactions.AnyAsync(entry => entry.UserId == user.Id));
    }

    [Fact]
    public async Task Detail_habitudes_affiche_la_journee_du_membre_uniquement()
    {
        await SignInNewMemberAsync();
        await using var db = _database.CreateContext();
        var user = await db.Users.SingleAsync(user => user.Email == Email);
        var own = new HabitEntry
        {
            UserId = user.Id,
            Date = DateTime.UtcNow.Date.AddDays(-2),
            CaffeineLastTime = TimeSpan.FromHours(10),
            ExerciseMinutes = 30,
            StressLevel = 4,
            Notes = "Marche après le travail"
        };
        var other = new HabitEntry
        {
            UserId = TestDatabase.UserId,
            Date = own.Date,
            StressLevel = 5,
            Notes = "Note d’un autre membre"
        };
        db.HabitEntries.AddRange(own, other);
        await db.SaveChangesAsync();

        var index = await _client.GetStringAsync("/jours?days=0");
        Assert.Contains($"/jours/{own.Id}", index);

        var page = WebUtility.HtmlDecode(await _client.GetStringAsync($"/jours/{own.Id}"));
        Assert.Contains(own.Notes, page);
        Assert.Contains($"/jours/{own.Id}/modifier", page);
        Assert.Contains($"/jours/{own.Id}/supprimer", page);
        Assert.Contains("night-detail-scale", page);

        using var foreign = await _client.GetAsync($"/jours/{other.Id}");
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
    }

    private async Task RegisterAsync()
    {
        using var response = await PostFormAsync("/register", "/register", new()
        {
            ["Email"] = Email,
            ["Password"] = Password,
            ["ConfirmPassword"] = Password,
            ["DateOfBirth"] = "2000-01-01",
            ["Timezone"] = "America/Toronto",
            ["TargetSleepHours"] = "8",
            ["Goal"] = "Mieux dormir",
            ["ConsentData"] = "true",
            ["AcknowledgeNotMedical"] = "true"
        });
        AssertRedirect(response, "/confirm-email");
    }

    private async Task ConfirmAsync()
    {
        var link = Assert.IsType<string>(_email.ConfirmationLink);
        using var response = await _client.GetAsync(link);
        response.EnsureSuccessStatusCode();
    }

    private Task<HttpResponseMessage> LoginAsync() => PostFormAsync("/login", "/login", new()
    {
        ["Email"] = Email,
        ["Password"] = Password
    });

    private async Task SignInNewMemberAsync()
    {
        await RegisterAsync();
        await ConfirmAsync();
        using var login = await LoginAsync();
        AssertRedirect(login, "/tableau-de-bord");
    }

    private Task<HttpResponseMessage> SaveNightAsync() => PostFormAsync("/nuits/nouvelle", "/nuits/nouvelle", new()
    {
        ["Date"] = NightDate,
        ["Bedtime"] = "23:00",
        ["WakeTime"] = "07:00",
        ["SleepOnsetMinutes"] = "10",
        ["Awakenings"] = "0",
        ["QualityRating"] = "8",
        ["RefreshmentRating"] = "8"
    });

    private async Task<HttpResponseMessage> PostFormAsync(
        string formPath, string postPath, Dictionary<string, string> fields)
    {
        using var page = await _client.GetAsync(formPath);
        page.EnsureSuccessStatusCode();
        var html = await page.Content.ReadAsStringAsync();
        var token = Regex.Match(html, """name="__RequestVerificationToken"[^>]*value="([^"]+)"[^>]*>""");
        Assert.True(token.Success, $"Jeton anti-CSRF absent sur {formPath}.");
        fields.Add("__RequestVerificationToken", WebUtility.HtmlDecode(token.Groups[1].Value));
        using var content = new FormUrlEncodedContent(fields);
        return await _client.PostAsync(postPath, content);
    }

    private static void AssertRedirect(HttpResponseMessage response, string path)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location?.OriginalString;
        Assert.Equal(path, location?.Split('?', 2)[0]);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        _database.Dispose();
    }

    private sealed class TestEmailSender : IAccountEmailSender
    {
        public string? ConfirmationLink { get; private set; }

        public Task SendAsync(string email, string subject, string link)
        {
            ConfirmationLink = link;
            return Task.CompletedTask;
        }

        public Task SendCodeAsync(string email, string subject, string code) => Task.CompletedTask;
    }
}
