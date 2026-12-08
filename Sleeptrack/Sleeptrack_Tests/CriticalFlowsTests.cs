using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sleeptrack_SaaS;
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
    public async Task La_configuration_2FA_affiche_un_QR_local_sans_mise_en_cache()
    {
        await SignInNewMemberAsync();

        using var setup = await _client.GetAsync("/settings/2fa");
        setup.EnsureSuccessStatusCode();
        Assert.True(setup.Headers.CacheControl?.NoStore);
        var html = await setup.Content.ReadAsStringAsync();
        var image = Regex.Match(html, "src=\"data:image/png;base64,([^\"]+)\"");
        Assert.True(image.Success);
        var png = Convert.FromBase64String(WebUtility.HtmlDecode(image.Groups[1].Value));
        Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, png[..8]);
        Assert.Contains("id=\"copy-authenticator-key\"", html);

        using var invalid = await PostFormAsync("/settings/2fa", "/settings/2fa", new() { ["Code"] = "invalid" });
        invalid.EnsureSuccessStatusCode();
        Assert.True(invalid.Headers.CacheControl?.NoStore);
        Assert.Contains(image.Value, await invalid.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Google_inscrit_le_courriel_verifie_et_conserve_le_retour_mobile()
    {
        using var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Authentication:Google:ClientId", "google-test-client");
            builder.UseSetting("Authentication:Google:ClientSecret", "fake-test-secret");
            builder.ConfigureTestServices(services => services.PostConfigure<GoogleOptions>("Google", options =>
                options.Backchannel = new HttpClient(new GoogleTestBackchannel())));
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        const string returnUrl = "/connect/authorize/callback?client_id=sleeptrack-mobile";
        using var challenge = await PostFormAsync("/login", "/login/google", new() { ["returnUrl"] = returnUrl }, client);
        Assert.Equal(HttpStatusCode.Redirect, challenge.StatusCode);
        var googleUrl = Assert.IsType<Uri>(challenge.Headers.Location);
        Assert.Equal("accounts.google.com", googleUrl.Host);
        var query = QueryHelpers.ParseQuery(googleUrl.Query);
        Assert.Equal("S256", query["code_challenge_method"].ToString());

        using var callback = await client.GetAsync(QueryHelpers.AddQueryString("/signin-google", new Dictionary<string, string?>
        {
            ["state"] = query["state"].ToString(), ["code"] = "fake-google-code"
        }));
        AssertRedirect(callback, "/login/google/complete");
        var registration = callback.Headers.Location!.OriginalString;
        var fields = new Dictionary<string, string>
        {
            ["Email"] = "different@example.test", ["DateOfBirth"] = "2000-01-01", ["Timezone"] = "America/Toronto",
            ["TargetSleepHours"] = "8", ["Goal"] = "Mieux dormir", ["ConsentData"] = "true",
            ["AcknowledgeNotMedical"] = "true", ["returnUrl"] = returnUrl
        };
        using var invalid = await PostFormAsync(registration, "/register/google", new(fields)
        {
            ["DateOfBirth"] = "2100-01-01"
        }, client);
        Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
        using var registered = await PostFormAsync(registration, "/register/google", fields, client);
        AssertRedirect(registered, "/connect/authorize/callback");
        Assert.Equal(returnUrl, registered.Headers.Location!.OriginalString);
        await using var db = _database.CreateContext();
        var user = await db.Users.SingleAsync(item => item.Email == Email);
        Assert.True(user.EmailConfirmed);
        Assert.NotNull(user.SensitiveDataConsentAt);
        Assert.Null(await db.Users.SingleOrDefaultAsync(item => item.Email == "different@example.test"));
        Assert.Equal(10, (await db.CreditTransactions.SingleAsync(item => item.UserId == user.Id)).Balance);
        Assert.Null(_email.ConfirmationLink);
    }

    private sealed class GoogleTestBackchannel : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var payload = request.RequestUri?.Host switch
            {
                "oauth2.googleapis.com" => """{"access_token":"fake-token","token_type":"Bearer"}""",
                "www.googleapis.com" => """{"sub":"google-test-subject","email":"integration@example.test","email_verified":true}""",
                _ => throw new InvalidOperationException("Unexpected Google request.")
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            });
        }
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

        var data = Sleeptrack_SaaS.Models.ReportJson.ReadData(savedReport.ScoresJson);
        data.AiSummary = "Ancien résumé enregistré en français.";
        data.AiSummaryLanguage = null;
        data.Points =
        [
            new(DateOnly.FromDateTime(savedReport.DateRangeStart), 1, 0, 0, 1, 0),
            new(DateOnly.FromDateTime(savedReport.DateRangeEnd).AddDays(1), 99, 40, 30, 29, 0)
        ];
        savedReport.ScoresJson = Sleeptrack_SaaS.Models.ReportJson.Serialize(data);
        await db.SaveChangesAsync();

        var expectedSummaries = new (string Culture, string Title, string Text)[]
        {
            ("fr-CA", "Résumé IA", "votre score global moyen"),
            ("en-CA", "AI summary", "your average overall score"),
            ("es-ES", "Resumen con IA", "su puntuación media global"),
            ("ar-MA", "ملخّص بالذكاء الاصطناعي", "متوسط نتيجتك الإجمالية"),
            ("hi-IN", "AI सारांश", "आपका औसत कुल स्कोर"),
            ("ht-HT", "Rezime IA", "nòt mwayèn global ou"),
            ("ja-JP", "AIによる要約", "総合スコアの平均"),
            ("ur-PK", "AI خلاصہ", "آپ کا اوسط مجموعی اسکور"),
            ("zh-CN", "AI小结", "您的综合平均分")
        };
        foreach (var (culture, title, text) in expectedSummaries)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/reports/{savedReport.Id}");
            request.Headers.AcceptLanguage.ParseAdd(culture);
            using var details = await _client.SendAsync(request);
            details.EnsureSuccessStatusCode();
            var markup = await details.Content.ReadAsStringAsync();
            var html = WebUtility.HtmlDecode(markup);
            Assert.Contains(title, html);
            Assert.Contains(text, html);
            Assert.DoesNotContain("Ancien résumé", html);
            var series = Regex.Match(markup, """<canvas id="sleep-trends"[^>]*data-series="([^"]+)"[^>]*>""");
            Assert.True(series.Success, "Les données du graphique du rapport sont absentes.");
            using var chart = JsonDocument.Parse(WebUtility.HtmlDecode(series.Groups[1].Value));
            Assert.Equal(2, chart.RootElement.GetProperty("labels").GetArrayLength());
            var dataset = Assert.Single(chart.RootElement.GetProperty("datasets").EnumerateArray());
            Assert.Equal("score", dataset.GetProperty("yAxisID").GetString());
            Assert.Equal(new[] { 1, 99 }, dataset.GetProperty("data").EnumerateArray().Select(point => point.GetInt32()).ToArray());
            Assert.Contains("1/100", html);
            Assert.Contains("99/100", html);
        }
        Assert.Equal(2, await db.CreditTransactions.CountAsync(entry => entry.UserId == savedReport.UserId));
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

    [Fact]
    public async Task Lectures_articles_publics_distinguent_les_navigateurs_et_alimentent_la_liste_admin()
    {
        await using var db = _database.CreateContext();
        var article = new Article { Title = "Article public", Slug = "article-public", PublishedAt = DateTime.UtcNow.AddDays(-1) };
        var other = new Article { Title = "Autre article", Slug = "autre-article", PublishedAt = article.PublishedAt };
        db.Articles.AddRange(article, other, new Article { Title = "Brouillon", Slug = "brouillon" });
        await db.SaveChangesAsync();

        using var visitor = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        await _client.GetStringAsync("/articles/article-public");
        await _client.GetStringAsync("/articles/article-public");
        await visitor.GetStringAsync("/articles/article-public");
        await _client.GetStringAsync("/articles/autre-article");

        using var draft = await _client.GetAsync("/articles/brouillon");
        using var missing = await _client.GetAsync("/articles/introuvable");
        Assert.Equal(HttpStatusCode.NotFound, draft.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var reads = await db.ArticleViews.OrderBy(read => read.Id).ToListAsync();
        Assert.Equal(4, reads.Count);
        var articleReads = reads.Where(read => read.ArticleId == article.Id).ToList();
        Assert.Equal(3, articleReads.Count);
        Assert.Equal(articleReads[0].VisitorHash, articleReads[1].VisitorHash);
        Assert.NotEqual(articleReads[0].VisitorHash, articleReads[2].VisitorHash);
        var otherRead = Assert.Single(reads, read => read.ArticleId == other.Id);
        Assert.NotEqual(articleReads[0].VisitorHash, otherRead.VisitorHash);

        await RegisterAsync();
        await ConfirmAsync();
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByEmailAsync(Email);
            Assert.True((await users.AddToRoleAsync(Assert.IsType<ApplicationUser>(user), AppRoles.Administrator)).Succeeded);
        }
        using var login = await LoginAsync();
        AssertRedirect(login, "/admin");
        var admin = await _client.GetStringAsync("/admin/articles");
        Assert.Matches(@"<td><a[^>]*>Article public</a></td>\s*<td>[^<]+</td>\s*<td>[^<]+</td>\s*<td>3</td>\s*<td>2</td>", admin);
    }

    [Fact]
    public async Task Routes_principales_chargent_React_et_redirigent_les_anciens_liens()
    {
        await SignInNewMemberAsync();

        var dashboard = await _client.GetStringAsync("/tableau-de-bord?days=30");
        Assert.Contains("react-dashboard.js", dashboard);
        Assert.DoesNotContain("dashboard-live.js", dashboard);
        using var oldDashboard = await _client.GetAsync("/tableau-de-bord/react?days=30");
        AssertRedirect(oldDashboard, "/tableau-de-bord");
        Assert.Contains("days=30", oldDashboard.Headers.Location!.OriginalString);

        var night = await _client.GetStringAsync("/nuits/nouvelle");
        Assert.Contains("react-night-form.js", night);
        Assert.Contains("__RequestVerificationToken", night);
        using var oldNight = await _client.GetAsync("/nuits/nouvelle/react");
        AssertRedirect(oldNight, "/nuits/nouvelle");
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
        string formPath, string postPath, Dictionary<string, string> fields, HttpClient? client = null)
    {
        client ??= _client;
        using var page = await client.GetAsync(formPath);
        page.EnsureSuccessStatusCode();
        var html = await page.Content.ReadAsStringAsync();
        var token = Regex.Match(html, """name="__RequestVerificationToken"[^>]*value="([^"]+)"[^>]*>""");
        Assert.True(token.Success, $"Jeton anti-CSRF absent sur {formPath}.");
        fields.Add("__RequestVerificationToken", WebUtility.HtmlDecode(token.Groups[1].Value));
        using var content = new FormUrlEncodedContent(fields);
        return await client.PostAsync(postPath, content);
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

        public Task SendNoticeAsync(string email, string subject, string htmlBody) => Task.CompletedTask;
    }
}
