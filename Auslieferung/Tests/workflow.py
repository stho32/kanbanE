"""Statischer Vertrag; actionlint prüft separat die Workflow-Syntax."""
from pathlib import Path
import re

from paket import MINDEST_LAUFZEIT


def pruefe_workflow(text):
    kopf, jobs = text.split('\njobs:\n', 1)
    ausloeser = kopf.split('\non:\n', 1)[1].split('\npermissions:', 1)[0]
    assert re.findall(r'^  (\w+):\s*$', ausloeser, re.M) == ['push', 'workflow_dispatch']
    assert "tags: ['v[0-9]+.[0-9]+.[0-9]+']" in ausloeser
    assert 'version:' in ausloeser and "default: '0.0.0'" in ausloeser
    assert kopf.split('\npermissions:\n')[1].strip() == 'contents: read'

    _, name_pruefen, pruefen, name_bauen, bauen, name_release, release = re.split(
        r'^  (\w+):\n', jobs, flags=re.M)
    assert (name_pruefen, name_bauen, name_release) == ('pruefen', 'bauen', 'veroeffentlichen')
    assert 'git merge-base --is-ancestor HEAD origin/main' in pruefen
    assert 'fetch-depth: 0' in pruefen
    assert 'needs: pruefen' in bauen and 'fail-fast: false' in bauen
    assert all(runner in bauen for runner in ('windows-latest', 'ubuntu-latest'))
    assert 'needs: [pruefen, bauen]' in release
    assert "if: github.event_name == 'push' && github.ref_type == 'tag'" in release
    for job in (pruefen, bauen):
        assert 'global-json-file: global.json' in job
        assert 'dotnet-version:' not in job
    schreibrechte = re.findall(r'^\s+(\w[\w-]*): write\s*$', text, re.M)
    assert schreibrechte == ['contents', 'id-token', 'attestations']
    assert re.findall(r'^\s+(\w[\w-]*): write\s*$', release, re.M) == schreibrechte
    aktionen = re.findall(r'\buses:\s*(\S+)', text)
    assert aktionen and all(re.fullmatch(r'actions/[\w-]+@[0-9a-f]{40}', aktion) for aktion in aktionen)
    assert 'write-all' not in text
    assert 'permissions' not in pruefen and 'permissions' not in bauen
    assert '::add-mask::$MSSQL_SA_PASSWORD' in bauen

    bescheinigung, veroeffentlichung = release.split('gh release create', 1)
    assert 'uses: actions/attest-build-provenance@' in bescheinigung
    assert 'subject-path:' in bescheinigung
    assert '--verify-tag' in veroeffentlichung and 'SHA256SUMS.txt' in veroeffentlichung
    assert '--notes' in veroeffentlichung and '--generate-notes' not in veroeffentlichung
    for archiv in ('linux-x64.tar.gz', 'win-x64.zip'):
        assert archiv in bescheinigung.split('subject-path:', 1)[1]
        assert archiv in veroeffentlichung


MUTANTEN = [
    ('write-all im Job bauen', '    runs-on: ${{ matrix.runner }}\n', '    runs-on: ${{ matrix.runner }}\n    permissions: write-all\n'),
    ('Schreibrecht im Job bauen als Fluss', '    runs-on: ${{ matrix.runner }}\n', '    runs-on: ${{ matrix.runner }}\n    permissions: {contents: write}\n'),
    ('Schreibrecht im Job bauen gequotet', '    runs-on: ${{ matrix.runner }}\n', "    runs-on: ${{ matrix.runner }}\n    permissions:\n      contents: 'write'\n"),
    ('write-all im Job veroeffentlichen', '      contents: write\n', '      contents: read\n    permissions: write-all\n'),
    ('Aktion ohne SHA', 'actions/checkout@', 'actions/checkout@v4 #'),
    ('Schwimmendes SDK bei Auslieferung', 'global-json-file: global.json', "dotnet-version: '10.0.x'"),
]


def pruefe_selbst(text):
    """Jeder Mutant des Workflows muss vom Vertrag erkannt werden."""
    pruefe_workflow(text)
    for name, alt, neu in MUTANTEN:
        mutant = text.replace(alt, neu, 1)
        assert mutant != text, f'Mutant [{name}] ändert nichts'
        try:
            pruefe_workflow(mutant)
        except AssertionError:
            continue
        raise SystemExit(f'Mutant [{name}] blieb unentdeckt')


def pruefe_laufzeitpin(projekt):
    """Das gebundene SDK kennt nur die GA-Laufzeit; die Pakete bekommen ihre Laufzeit daher fest aus dem Projekt."""
    version = re.search(r'<KanbanELaufzeit>(\d+)\.(\d+)\.(\d+)</KanbanELaufzeit>', projekt)
    assert version, 'KanbanELaufzeit fehlt'
    assert tuple(map(int, version.groups())) >= MINDEST_LAUFZEIT, 'KanbanELaufzeit unter dem Mindeststand'
    for name in ('Microsoft.NETCore.App', 'Microsoft.AspNetCore.App'):
        assert (f'<KnownFrameworkReference Update="{name}" '
                'LatestRuntimeFrameworkVersion="$(KanbanELaufzeit)" />') in projekt, name


PIN_MUTANTEN = [
    ('Pin entfernt', '<KanbanELaufzeit>', '<Anderes>'),
    ('GA-Laufzeit', '<KanbanELaufzeit>10.0.15<', '<KanbanELaufzeit>10.0.0<'),
    ('ASP.NET ohne Pin', 'Update="Microsoft.AspNetCore.App"', 'Update="Microsoft.AspNetCore.Server"'),
    ('NETCore ohne Pin', 'Update="Microsoft.NETCore.App"', 'Update="Microsoft.NETCore.Foo"'),
    ('feste Version statt Eigenschaft', 'LatestRuntimeFrameworkVersion="$(KanbanELaufzeit)"', 'LatestRuntimeFrameworkVersion="10.0.0"'),
]


def pruefe_pin_selbst(projekt):
    pruefe_laufzeitpin(projekt)
    for name, alt, neu in PIN_MUTANTEN:
        mutant = projekt.replace(alt, neu, 1)
        assert mutant != projekt, f'Mutant [{name}] ändert nichts'
        try:
            pruefe_laufzeitpin(mutant)
        except AssertionError:
            continue
        raise SystemExit(f'Mutant [{name}] blieb unentdeckt')


if __name__ == '__main__':
    workflow = Path('.github/workflows/release.yml').read_text(encoding='utf-8')
    pruefe_selbst(workflow)
    pruefe_pin_selbst(Path('Source/KanbanE.Web/KanbanE.Web.csproj').read_text(encoding='utf-8'))
    print(f'Workflow-Vertrag: Auslöser, Rechte, Wächter, SHA-Bindung, zwei Bescheinigungen und Assets geprüft; {len(MUTANTEN)} Mutanten erkannt')
    print(f'Laufzeit-Pin: KanbanE.Web.csproj hält Mindeststand und beide Rahmen fest; {len(PIN_MUTANTEN)} Mutanten erkannt')
