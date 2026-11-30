using Sleeptrack_SaaS.Services;
using Xunit;

namespace Sleeptrack.Tests;

public class HabitScoringBaselineTests
{
    [Fact]
    public void Retourne_null_sans_habitudes()
    {
        Assert.Null(HabitScoring.Calculate(null, TestData.Bedtime(23), TestData.Zone));
    }

    [Fact]
    public void Atteint_cent_avec_une_journee_ideale()
    {
        var habits = TestData.Habits();

        Assert.Equal<int?>(100, HabitScoring.Calculate(habits, TestData.Bedtime(23), TestData.Zone));
    }

    [Fact]
    public void Descend_a_dix_avec_une_journee_catastrophique()
    {
        var habits = TestData.Habits(
            caffeine: new TimeSpan(22, 0, 0),
            alcohol: 5,
            screen: 600,
            exercise: 0,
            stress: 10,
            naps: 480);

        Assert.Equal<int?>(10, HabitScoring.Calculate(habits, TestData.Bedtime(23), TestData.Zone));
    }
}

public class CaffeinePenaltyTests
{
    [Theory]
    [InlineData(15, 100)]   // 8 h avant le coucher : aucune penalite
    [InlineData(16, 95)]    // 7 h
    [InlineData(17, 95)]    // 6 h pile
    [InlineData(18, 90)]    // 5 h
    [InlineData(19, 90)]    // 4 h pile
    [InlineData(20, 80)]    // 3 h
    [InlineData(22, 80)]    // 1 h
    public void Penalise_selon_lecart_avec_le_coucher(int caffeineHour, int expected)
    {
        var habits = TestData.Habits(caffeine: new TimeSpan(caffeineHour, 0, 0));

        Assert.Equal<int?>(expected, HabitScoring.Calculate(habits, TestData.Bedtime(23), TestData.Zone));
    }

    [Fact]
    public void Ne_penalise_pas_sans_cafeine()
    {
        var habits = TestData.Habits(caffeine: null);

        Assert.Equal<int?>(100, HabitScoring.Calculate(habits, TestData.Bedtime(23), TestData.Zone));
    }

    [Fact]
    public void Ne_penalise_pas_sans_heure_de_coucher_connue()
    {
        var habits = TestData.Habits(caffeine: new TimeSpan(22, 0, 0));

        Assert.Equal<int?>(100, HabitScoring.Calculate(habits, null, TestData.Zone));
    }
}

public class AlcoholPenaltyTests
{
    [Theory]
    [InlineData(0, 100)]
    [InlineData(1, 95)]
    [InlineData(2, 90)]
    [InlineData(3, 80)]
    [InlineData(12, 80)]
    public void Penalise_selon_le_nombre_de_verres(int drinks, int expected)
    {
        var habits = TestData.Habits(alcohol: drinks);

        Assert.Equal<int?>(expected, HabitScoring.Calculate(habits, TestData.Bedtime(23), TestData.Zone));
    }
}

public class ScreenPenaltyTests
{
    [Theory]
    [InlineData(0, 100)]
    [InlineData(30, 100)]
    [InlineData(31, 95)]
    [InlineData(60, 95)]
    [InlineData(61, 90)]
    [InlineData(120, 90)]
    [InlineData(121, 85)]
    [InlineData(600, 85)]
    public void Penalise_selon_les_minutes_decran(int minutes, int expected)
    {
        var habits = TestData.Habits(screen: minutes);

        Assert.Equal<int?>(expected, HabitScoring.Calculate(habits, TestData.Bedtime(23), TestData.Zone));
    }
}

public class ExercisePenaltyTests
{
    [Theory]
    [InlineData(0, 90)]
    [InlineData(19, 90)]
    [InlineData(20, 100)]
    [InlineData(180, 100)]
    public void Penalise_en_tout_ou_rien_sous_vingt_minutes(int minutes, int expected)
    {
        var habits = TestData.Habits(exercise: minutes);

        Assert.Equal<int?>(expected, HabitScoring.Calculate(habits, TestData.Bedtime(23), TestData.Zone));
    }
}

public class StressPenaltyTests
{
    [Theory]
    [InlineData(1, 100)]
    [InlineData(3, 100)]
    [InlineData(4, 95)]
    [InlineData(6, 95)]
    [InlineData(7, 90)]
    [InlineData(8, 90)]
    [InlineData(9, 85)]
    [InlineData(10, 85)]
    public void Penalise_selon_le_niveau_de_stress(int level, int expected)
    {
        var habits = TestData.Habits(stress: level);

        Assert.Equal<int?>(expected, HabitScoring.Calculate(habits, TestData.Bedtime(23), TestData.Zone));
    }
}

public class NapPenaltyTests
{
    [Theory]
    [InlineData(0, 100)]
    [InlineData(30, 100)]
    [InlineData(31, 95)]
    [InlineData(60, 95)]
    [InlineData(61, 90)]
    [InlineData(480, 90)]
    public void Penalise_selon_la_duree_des_siestes(int minutes, int expected)
    {
        var habits = TestData.Habits(naps: minutes);

        Assert.Equal<int?>(expected, HabitScoring.Calculate(habits, TestData.Bedtime(23), TestData.Zone));
    }
}

public class HabitDeterminismTests
{
    [Fact]
    public void Deux_calculs_sur_les_memes_entrees_donnent_le_meme_score()
    {
        var habits = TestData.Habits(
            caffeine: new TimeSpan(18, 30, 0),
            alcohol: 2,
            screen: 75,
            exercise: 15,
            stress: 7,
            naps: 45);
        var bedtime = TestData.Bedtime(23);

        var first = HabitScoring.Calculate(habits, bedtime, TestData.Zone);
        var second = HabitScoring.Calculate(habits, bedtime, TestData.Zone);

        Assert.Equal(first, second);
    }

    [Fact]
    public void Ne_descend_jamais_sous_zero_ni_au_dessus_de_cent()
    {
        var worst = HabitScoring.Calculate(
            TestData.Habits(new TimeSpan(22, 30, 0), 9, 900, 0, 10, 600),
            TestData.Bedtime(23), TestData.Zone);
        var best = HabitScoring.Calculate(TestData.Habits(), TestData.Bedtime(23), TestData.Zone);

        Assert.InRange(worst!.Value, 0, 100);
        Assert.InRange(best!.Value, 0, 100);
    }
}
