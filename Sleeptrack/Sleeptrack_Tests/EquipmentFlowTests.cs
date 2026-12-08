using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sleeptrack_SaaS.Areas.Public.Controllers;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Xunit;

namespace Sleeptrack.Tests;

public sealed class EquipmentFlowTests
{
    [Fact]
    public async Task Administration_cree_les_equipements_et_conserve_une_photo_importee()
    {
        using var database = new TestDatabase();
        const string email = "equipements@example.test";
        var password = $"Equipement!{Guid.NewGuid():N}";
        var directory = Path.Combine(Path.GetTempPath(), $"sleeptrack-photos-{Guid.NewGuid():N}");
        using var factory = new WebApplicationFactory<AccountController>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("IntegrationTests");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Admin:Email"] = email,
                    ["Admin:Password"] = password,
                    ["EquipmentPhotos:Directory"] = directory
                }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<AppDbContext>();
                services.AddScoped<AppDbContext>(_ => database.CreateContext());
            });
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        try
        {
            using var login = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = email,
                ["Password"] = password,
                ["__RequestVerificationToken"] = await TokenAsync(client, "/login")
            });
            using var signedIn = await client.PostAsync("/login", login);
            Assert.Equal("/admin", signedIn.Headers.Location?.OriginalString);

            const string create = "/admin/equipment/new";
            using var withoutPhoto = await SaveAsync(client, create, "Sans photo");
            Assert.Equal(HttpStatusCode.OK, withoutPhoto.StatusCode);
            var invalidForm = await withoutPhoto.Content.ReadAsStringAsync();
            Assert.Contains("data-valmsg-for=\"ImageUrl\"", invalidForm);
            Assert.Contains("La photo de l", WebUtility.HtmlDecode(invalidForm));

            using var mask = await SaveAsync(client, create, "Masque",
                imageUrl: "https://example.test/masque.png", displayOrder: 20);
            Assert.Equal(HttpStatusCode.Redirect, mask.StatusCode);

            using var remotePhoto = await SaveAsync(client, create, "Lampe",
                imageUrl: "https://example.test/lampe.png", displayOrder: 10);
            Assert.Equal(HttpStatusCode.Redirect, remotePhoto.StatusCode);

            using var invalid = await SaveAsync(client, create, "Invalide", "faux fichier d’image"u8.ToArray());
            Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);

            var png = Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZkAAAAASUVORK5CYII=");
            using var uploaded = await SaveAsync(client, create, "Bouchons", png);
            Assert.Equal(HttpStatusCode.Redirect, uploaded.StatusCode);

            await using var db = database.CreateContext();
            var items = await db.Equipment.OrderBy(item => item.Id).ToListAsync();
            Assert.Equal(3, items.Count);
            using var visitor = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
            var catalog = await visitor.GetStringAsync("/equipment");
            var productNames = Regex.Matches(catalog, @"<h2>(Masque|Lampe|Bouchons)</h2>")
                .Select(match => match.Groups[1].Value).ToArray();
            Assert.Equal(new[] { "Bouchons", "Lampe", "Masque" }, productNames);
            var partnerPath = $"/equipment/{items[0].Id}/partner";
            Assert.Contains($"href=\"{partnerPath}\"", catalog);
            Assert.Contains("rel=\"sponsored noopener\"", catalog);

            db.EquipmentClicks.Add(new EquipmentClick
            {
                EquipmentId = items[0].Id,
                ClickedAt = DateTime.UtcNow.AddDays(-31)
            });
            await db.SaveChangesAsync();
            using var click = await visitor.GetAsync(partnerPath);
            Assert.Equal(HttpStatusCode.Redirect, click.StatusCode);
            Assert.Equal("https://example.test/produit", click.Headers.Location?.AbsoluteUri);
            Assert.True(click.Headers.CacheControl?.NoStore);
            using var missing = await visitor.GetAsync("/equipment/2147483647/partner");
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            Assert.Equal(2, await db.EquipmentClicks.CountAsync());
            Assert.All(await db.EquipmentClicks.ToListAsync(), click => Assert.Equal(items[0].Id, click.EquipmentId));
            var adminCatalog = await client.GetStringAsync("/admin/equipment");
            Assert.Matches(@"<td><a[^>]*>Masque</a></td>\s*<td>Sommeil</td>\s*<td>20</td>\s*<td>1</td>", adminCatalog);
            Assert.Matches(@"<td><a[^>]*>Lampe</a></td>\s*<td>Sommeil</td>\s*<td>10</td>\s*<td>0</td>", adminCatalog);
            Assert.Equal("https://example.test/masque.png", items[0].ImageUrl);
            Assert.Equal("https://example.test/lampe.png", items[1].ImageUrl);
            var equipment = items[2];
            var url = Assert.IsType<string>(equipment.ImageUrl);

            using var edit = await SaveAsync(client, $"/admin/equipment/{equipment.Id}/edit", "Bouchons modifiés");
            Assert.Equal(HttpStatusCode.Redirect, edit.StatusCode);
            await db.Entry(equipment).ReloadAsync();
            Assert.Equal(url, equipment.ImageUrl);

            using var photo = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, photo.StatusCode);
            Assert.Equal("image/png", photo.Content.Headers.ContentType?.MediaType);
            Assert.Equal(png, await photo.Content.ReadAsByteArrayAsync());
            Assert.Contains(url, await client.GetStringAsync("/equipment"));

            using var replacement = await SaveAsync(client, $"/admin/equipment/{equipment.Id}/edit", equipment.Name, png);
            Assert.Equal(HttpStatusCode.Redirect, replacement.StatusCode);
            await db.Entry(equipment).ReloadAsync();
            Assert.NotEqual(url, equipment.ImageUrl);
            using var oldPhoto = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.NotFound, oldPhoto.StatusCode);
            Assert.Contains(equipment.ImageUrl!, await client.GetStringAsync("/equipment"));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                foreach (var path in Directory.EnumerateFiles(directory))
                    File.Delete(path);
                Directory.Delete(directory);
            }
        }
    }

    private static async Task<HttpResponseMessage> SaveAsync(HttpClient client, string url, string name,
        byte[]? photo = null, string? imageUrl = null, int displayOrder = 0)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(await TokenAsync(client, url)), "__RequestVerificationToken");
        form.Add(new StringContent(name), "Name");
        form.Add(new StringContent("Description de test"), "Description");
        form.Add(new StringContent("Sommeil"), "Category");
        form.Add(new StringContent("https://example.test/produit"), "AffiliateUrl");
        form.Add(new StringContent(displayOrder.ToString(System.Globalization.CultureInfo.InvariantCulture)), "DisplayOrder");
        if (imageUrl is not null)
            form.Add(new StringContent(imageUrl), "ImageUrl");
        if (photo is not null)
        {
            var content = new ByteArrayContent(photo);
            content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(content, "ImageFile", "photo.png");
        }
        return await client.PostAsync(url, form);
    }

    private static async Task<string> TokenAsync(HttpClient client, string url)
    {
        var page = await client.GetStringAsync(url);
        var token = Regex.Match(page, """name="__RequestVerificationToken"[^>]*value="([^"]+)"[^>]*>""");
        Assert.True(token.Success, $"Jeton absent sur {url}.");
        return WebUtility.HtmlDecode(token.Groups[1].Value);
    }
}
