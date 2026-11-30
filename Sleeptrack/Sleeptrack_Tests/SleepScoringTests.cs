using System.Text.Json;
using Sleeptrack_SaaS.Services;
using Xunit;

namespace Sleeptrack.Tests;

public class MinutesAsleepTests
{
    [Fact]
    public void Retire_lendormissement_et_cinq_minutes_par_reveil()
    {
        var night = TestData.Night(minutesInBed: 480, onset: 20, awakenings: 2);

        Assert.Equal(450d, SleepScoring.MinutesAsleep(night, TestData.Zone));
    }

    [Fact]
    public void Ne_descend_jamais_sous_zero()
    {
        var night = TestData.Night(minutesInBed: 30, onset: 40);

        Assert.Equal(0d, SleepScoring.MinutesAsleep(night, TestData.Zone));
    }

    [Fact]
    public void Compte_les_nuits_qui_traversent_minuit()
    {
        var night = TestData.Night(minutesInBed: 480, bedHour: 23);

        Assert.Equal(480d, SleepScoring.MinutesAsleep(night, TestData.Zone));
    }
}

public class DurationScoreTests
{
    [Theory]
    [InlineData(480, 40)]   
    [InlineData(510, 40)]  
    [InlineData(450, 40)]  
    [InlineData(449, 32)]   
    [InlineData(420, 32)]  
    [InlineData(419, 24)]  
    [InlineData(390, 24)]  
    [InlineData(389, 16)]   
    [InlineData(360, 16)]  
    [InlineData(359, 8)]  
    [InlineData(300, 8)]   
    [InlineData(299, 0)]    
    public void Suit_les_paliers_decart_avec_la_cible(int minutesInBed, int expected)
    {
        var night = TestData.Night(minutesInBed);
        var score = TestData.Score();

        SleepScoring.Update(score, night, [night], TestData.TargetHours, TestData.Zone);

        Assert.Equal((decimal)expected, score.DurationScore);
    }

    [Fact]
    public void Vaut_zero_quand_le_temps_de_sommeil_est_nul()
    {
        var night = TestData.Night(minutesInBed: 0);
        var score = TestData.Score();

        SleepScoring.Update(score, night, [night], TestData.TargetHours, TestData.Zone);

        Assert.Equal(0m, score.DurationScore);
    }
}

public class QualityScoreTests
{
    [Fact]
    public void Atteint_trente_avec_une_nuit_parfaite()
    {

        var night = TestData.Night(minutesInBed: 480, quality: 10, refreshment: 10);
        var score = TestData.Score();

        SleepScoring.Update(score, night, [night], TestData.TargetHours, TestData.Zone);

        Assert.Equal(30m, score.QualityScore);
    }

    [Fact]
    public void Naccorde_aucun_point_defficacite_sous_le_seuil()
    {
        var night = TestData.Night(minutesInBed: 600, onset: 120, awakenings: 18, quality: 1, refreshment: 1);
        var score = TestData.Score();

        SleepScoring.Update(score, night, [night], TestData.TargetHours, TestData.Zone);

        Assert.Equal(2m, score.QualityScore);
    }

    [Fact]
    public void Compte_les_points_defficacite_au_dessus_du_seuil()
    {
        var night = TestData.Night(minutesInBed: 600, onset: 120, quality: 6, refreshment: 6);
        var score = TestData.Score();

        SleepScoring.Update(score, night, [night], TestData.TargetHours, TestData.Zone);

        Assert.Equal(18m, score.QualityScore);
    }

    [Fact]
    public void Arrondit_les_demis_vers_le_haut()
    {
        // 1,5 + 0 + 1,0 = 2,5 doit donner 3 et non 2.
        var night = TestData.Night(minutesInBed: 600, onset: 120, awakenings: 18, quality: 1, refreshment: 2);
        var score = TestData.Score();

        SleepScoring.Update(score, night, [night], TestData.TargetHours, TestData.Zone);

        Assert.Equal(3m, score.QualityScore);
    }
}

public class RoutineScoreTests
{
    [Fact]
    public void Donne_la_moitie_des_points_quand_lhistorique_est_trop_court()
    {
        var night = TestData.Night(480);
        var window = new[] { night, TestData.Night(480, dayOffset: -1) };
        var score = TestData.Score();

        SleepScoring.Update(score, night, window, TestData.TargetHours, TestData.Zone);

        Assert.Equal(15m, score.RoutineScore);
    }

    [Fact]
    public void Signale_lhistorique_trop_court_dans_le_detail()
    {
        var night = TestData.Night(480);
        var score = TestData.Score();

        SleepScoring.Update(score, night, [night], TestData.TargetHours, TestData.Zone);

        using var detail = JsonDocument.Parse(score.ComponentsJson);
        Assert.True(detail.RootElement.GetProperty("routine").GetProperty("insufficientData").GetBoolean());
    }

    [Fact]
    public void Atteint_trente_avec_des_horaires_identiques()
    {
        var night = TestData.Night(480);
        var window = new[]
        {
            night,
            TestData.Night(480, dayOffset: -1),
            TestData.Night(480, dayOffset: -2)
        };
        var score = TestData.Score();

        SleepScoring.Update(score, night, window, TestData.TargetHours, TestData.Zone);

        Assert.Equal(30m, score.RoutineScore);
    }

    [Fact]
    public void Baisse_quand_les_horaires_varient_dune_heure()
    {
        var night = TestData.Night(480, bedHour: 23);
        var window = new[]
        {
            night,
            TestData.Night(480, bedHour: 22, dayOffset: -1),
            TestData.Night(480, bedHour: 0, dayOffset: -2)
        };
        var score = TestData.Score();

        SleepScoring.Update(score, night, window, TestData.TargetHours, TestData.Zone);

        Assert.Equal(16m, score.RoutineScore);
    }

    [Fact]
    public void Tombe_a_zero_quand_les_horaires_sont_disperses()
    {

        var night = TestData.Night(480, bedHour: 23);
        var window = new[]
        {
            night,
            TestData.Night(480, bedHour: 20, dayOffset: -1),
            TestData.Night(480, bedHour: 2, dayOffset: -2)
        };
        var score = TestData.Score();

        SleepScoring.Update(score, night, window, TestData.TargetHours, TestData.Zone);

        Assert.Equal(0m, score.RoutineScore);
    }
}

public class TotalScoreTests
{
    [Fact]
    public void Vaut_la_somme_des_trois_composantes()
    {
        var night = TestData.Night(480, quality: 7, refreshment: 8);
        var score = TestData.Score();

        SleepScoring.Update(score, night, [night], TestData.TargetHours, TestData.Zone);

        Assert.Equal(score.DurationScore + score.QualityScore + score.RoutineScore, score.TotalScore);
    }

    [Fact]
    public void Atteint_cent_avec_une_nuit_parfaite_et_des_horaires_reguliers()
    {
        var night = TestData.Night(480, quality: 10, refreshment: 10);
        var window = new[]
        {
            night,
            TestData.Night(480, dayOffset: -1),
            TestData.Night(480, dayOffset: -2)
        };
        var score = TestData.Score();

        SleepScoring.Update(score, night, window, TestData.TargetHours, TestData.Zone);

        Assert.Equal(100m, score.TotalScore);
    }
}

public class DeterminismTests
{
    [Fact]
    public void Deux_calculs_sur_les_memes_entrees_donnent_le_meme_score()
    {
        var night = TestData.Night(437, onset: 25, awakenings: 3, quality: 7, refreshment: 6);
        var window = new[] { night, TestData.Night(400, dayOffset: -1), TestData.Night(500, dayOffset: -2) };

        var first = TestData.Score();
        var second = TestData.Score();

        SleepScoring.Update(first, night, window, TestData.TargetHours, TestData.Zone);
        SleepScoring.Update(second, night, window, TestData.TargetHours, TestData.Zone);

        Assert.Equal(first.TotalScore, second.TotalScore);
        Assert.Equal(first.ComponentsJson, second.ComponentsJson);
    }

    [Fact]
    public void Le_recalcul_sur_la_meme_ligne_est_idempotent()
    {
        var night = TestData.Night(437, onset: 25, awakenings: 3, quality: 7, refreshment: 6);
        var window = new[] { night, TestData.Night(400, dayOffset: -1), TestData.Night(500, dayOffset: -2) };
        var score = TestData.Score();

        SleepScoring.Update(score, night, window, TestData.TargetHours, TestData.Zone);
        var total = score.TotalScore;
        var detail = score.ComponentsJson;

        SleepScoring.Update(score, night, window, TestData.TargetHours, TestData.Zone);

        Assert.Equal(total, score.TotalScore);
        Assert.Equal(detail, score.ComponentsJson);
    }

    [Fact]
    public void Le_detail_porte_la_version_de_lalgorithme()
    {
        var night = TestData.Night(480);
        var score = TestData.Score();

        SleepScoring.Update(score, night, [night], TestData.TargetHours, TestData.Zone);

        using var detail = JsonDocument.Parse(score.ComponentsJson);
        Assert.Equal(1, detail.RootElement.GetProperty("algorithmVersion").GetInt32());
    }
}