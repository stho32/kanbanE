using KanbanE.BL.Instanz;

namespace KanbanE.BL.Tests.Instanz;

[TestFixture]
public class ProgrammversionTests
{
    [Test]
    public void Die_version_ist_die_informationsversion_der_assembly_ohne_quellrevision()
    {
        Assert.That(Programmversion.Lies(), Does.Match(@"^\d+\.\d+\.\d+$"));
    }
}
