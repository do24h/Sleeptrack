using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Sleeptrack.Tests;


public class ScoreServiceTests
{
    [Fact]
    public async Task Cree_une_ligne_de_score_pour_la_nuit_enregistree()
    {
        using var test = new TestDatabase();
        var night = TestData.Night(480, quality: 7, refreshment: 7);
        await test.AddNightAsync(night);

        await test.Service.RecalculateAsync(TestDatabase.UserId, night.Date, null, TestData.Zone);
        await test.Db.SaveChangesAsync();

        var scores = await test.ScoresAsync();
        var saved = Assert.Single(scores);
        Assert.Equal(night.Date, saved.Date);
        Assert.True(saved.TotalScore > 0);
    }

    [Fact]
    public async Task Le_recalcul_ne_cree_pas_de_doublon_et_ne_change_pas_le_score()
    {
        using var test = new TestDatabase();
        var night = TestData.Night(437, onset: 25, awakenings: 3, quality: 7, refreshment: 6);
        await test.AddNightAsync(night);

        await test.Service.RecalculateAsync(TestDatabase.UserId, night.Date, null, TestData.Zone);
        await test.Db.SaveChangesAsync();

        var first = Assert.Single(await test.ScoresAsync());

        await test.Service.RecalculateAsync(TestDatabase.UserId, night.Date, null, TestData.Zone);
        await test.Db.SaveChangesAsync();

        var second = Assert.Single(await test.ScoresAsync());
        Assert.Equal(first.Id, second.Id);
        Assert.Equal(first.TotalScore, second.TotalScore);
        Assert.Equal(first.DurationScore, second.DurationScore);
        Assert.Equal(first.QualityScore, second.QualityScore);
        Assert.Equal(first.RoutineScore, second.RoutineScore);
        Assert.Equal(first.ComponentsJson, second.ComponentsJson);
    }

    [Fact]
    public async Task Supprime_le_score_quand_la_nuit_disparait()
    {
        using var test = new TestDatabase();
        var night = TestData.Night(480);
        await test.AddNightAsync(night);

        await test.Service.RecalculateAsync(TestDatabase.UserId, night.Date, null, TestData.Zone);
        await test.Db.SaveChangesAsync();
        Assert.Single(await test.ScoresAsync());

        test.Db.SleepEntries.Remove(night);
        await test.Db.SaveChangesAsync();

        await test.Service.RecalculateAsync(TestDatabase.UserId, night.Date, null, TestData.Zone);
        await test.Db.SaveChangesAsync();

        Assert.Empty(await test.ScoresAsync());
    }

    [Fact]
    public async Task Enregistre_le_score_dhabitudes_sur_la_nuit_du_meme_jour()
    {
        using var test = new TestDatabase();
        var night = TestData.Night(480);
        await test.AddNightAsync(night);
        await test.AddHabitsAsync(TestData.Habits());

        await test.Service.RecalculateAsync(TestDatabase.UserId, night.Date, null, TestData.Zone);
        await test.Db.SaveChangesAsync();

        var saved = Assert.Single(await test.ScoresAsync());
        Assert.Equal<decimal?>(100m, saved.HabitScore);
    }

    [Fact]
    public async Task Met_a_jour_le_score_dhabitudes_quand_la_journee_change()
    {
        using var test = new TestDatabase();
        var night = TestData.Night(480);
        await test.AddNightAsync(night);
        var habits = TestData.Habits();
        await test.AddHabitsAsync(habits);

        await test.Service.RecalculateAsync(TestDatabase.UserId, night.Date, null, TestData.Zone);
        await test.Db.SaveChangesAsync();
        Assert.Equal<decimal?>(100m, Assert.Single(await test.ScoresAsync()).HabitScore);

        habits.StressLevel = 10;
        habits.AlcoholDrinks = 5;
        await test.Service.RecalculateHabitScoreAsync(TestDatabase.UserId, habits.Date, habits, TestData.Zone);
        await test.Db.SaveChangesAsync();

        Assert.Equal<decimal?>(65m, Assert.Single(await test.ScoresAsync()).HabitScore);
    }

    [Fact]
    public async Task Efface_le_score_dhabitudes_quand_la_journee_est_supprimee()
    {
        using var test = new TestDatabase();
        var night = TestData.Night(480);
        await test.AddNightAsync(night);
        await test.AddHabitsAsync(TestData.Habits());

        await test.Service.RecalculateAsync(TestDatabase.UserId, night.Date, null, TestData.Zone);
        await test.Db.SaveChangesAsync();

        await test.Service.RecalculateHabitScoreAsync(TestDatabase.UserId, night.Date, null, TestData.Zone);
        await test.Db.SaveChangesAsync();

        Assert.Null(Assert.Single(await test.ScoresAsync()).HabitScore);
    }

    [Fact]
    public async Task Ne_cree_aucun_score_pour_une_journee_sans_nuit()
    {
        using var test = new TestDatabase();
        var habits = TestData.Habits();
        await test.AddHabitsAsync(habits);

        await test.Service.RecalculateHabitScoreAsync(TestDatabase.UserId, habits.Date, habits, TestData.Zone);
        await test.Db.SaveChangesAsync();

        // Un SleepScore n'existe que s'il y a une nuit : c'est le choix de conception de l'equipe.
        Assert.Empty(await test.ScoresAsync());
    }
}