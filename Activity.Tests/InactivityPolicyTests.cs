using Activity.Api.Domain;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Activity.Tests;

// Unit tests af InactivityPolicy: reglen om, hvornår et medlem regnes for inaktivt,
// og beregningen af, hvor mange dage der er gået siden sidste aktivitet.
// Alle tests bruger et fast tidspunkt (now), så resultatet ikke afhænger af, hvornår de køres.
[TestClass]
public class InactivityPolicyTests
{
    // Grænsen er 14 dage. I produktion kommer den fra konfiguration.
    private readonly InactivityPolicy _policy = new(TimeSpan.FromDays(14));

    // Normal adfærd: 13 dage siden sidste aktivitet er under grænsen,
    // så medlemmet er stadig aktivt.
    [TestMethod]
    public void IsInactive_Under14Days_ReturnsFalse()
    {
        var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var lastActivity = now.AddDays(-13);

        var result = _policy.IsInactive(lastActivity, now);

        Assert.IsFalse(result);
    }

    // Kanttilfælde: præcis 14 dage. Vi har besluttet, at grænsen er inklusiv (>=),
    // så præcis 14 dage regnes som inaktiv. Testen dokumenterer den beslutning.
    [TestMethod]
    public void IsInactive_Exact14Days_ReturnsTrue()
    {
        var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var lastActivity = now.AddDays(-14);

        var result = _policy.IsInactive(lastActivity, now);

        Assert.IsTrue(result);
    }

    // Kanttilfælde: medlemmet har aldrig registreret aktivitet (null).
    // Det regnes som inaktivt, så et nyt medlem uden aktivitet også får opfølgning.
    [TestMethod]
    public void IsInactive_NoActivity_ReturnsTrue()
    {
        var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

        var result = _policy.IsInactive(null, now);

        Assert.IsTrue(result);
    }

    // TDD runde 1 (rød, derefter grøn med den dummeste kode):
    // 14 dage siden giver 14. Først fejlede testen, og den mindste kode, der fik
    // den til at bestå, var bare at returnere 14.
    [TestMethod]
    public void DaysSinceLastActivity_14Days_Returns14()
    {
        var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var lastActivity = now.AddDays(-14);

        var result = _policy.DaysSinceLastActivity(lastActivity, now);

        Assert.AreEqual(14, result);
    }

    // TDD runde 2 (rød igen): 3 dage siden giver 3.
    // Den dumme kode fra runde 1 kunne ikke klare det, så testen tvang
    // os til at skrive den rigtige beregning med forskellen i dage.
    [TestMethod]
    public void DaysSinceLastActivity_3Days_Returns3()
    {
        var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var lastActivity = now.AddDays(-3);

        var result = _policy.DaysSinceLastActivity(lastActivity, now);

        Assert.AreEqual(3, result);
    }

    // TDD runde 3 (kanttilfælde, rød): ingen aktivitet giver -1.
    // Testen fandt en fejl: koden gik ned, når datoen var null. Rettelsen er,
    // at metoden returnerer -1, som betyder "ukendt antal dage".
    [TestMethod]
    public void DaysSinceLastActivity_NoActivity_ReturnsMinus1()
    {
        var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

        var result = _policy.DaysSinceLastActivity(null, now);

        Assert.AreEqual(-1, result);
    }
}