using System.Reflection;
using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Benutzer;

// A6 der Angriffsmatrix I0017: ohne Vorgabewert muss jede Auflösung die Passwortpflicht ausdrücklich nennen (fail-closed).
[TestFixture]
public class AngemeldeterBenutzerTests
{
    [Test]
    public void Wenn_ein_angemeldeter_benutzer_entsteht_dann_hat_die_passwortpflicht_keinen_vorgabewert()
    {
        var konstruktoren = typeof(AngemeldeterBenutzer).GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .Where(konstruktor => konstruktor.GetParameters().Any(parameter => parameter.ParameterType != typeof(AngemeldeterBenutzer)))
            .ToArray();

        Assert.That(konstruktoren, Has.Length.EqualTo(1));
        var pflicht = konstruktoren[0].GetParameters().Single(parameter => parameter.Name == nameof(AngemeldeterBenutzer.MussPasswortAendern));
        Assert.That(pflicht.HasDefaultValue, Is.False);
    }
}
