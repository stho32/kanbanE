"""Prüft den tatsächlichen Inhalt des gebauten Archivs, nicht den Staging-Ordner."""
from pathlib import Path
import re
import sys
import tarfile
import zipfile


# Mindeststand der ausgelieferten Laufzeit (Kestrel am Netz): ein Patchstand der Reihe 10.0,
# nie die GA-Version 10.0.0. Beim Anheben der Laufzeit in KanbanE.Web.csproj mit anheben.
MINDEST_LAUFZEIT = (10, 0, 15)
LAUFZEITEN = ('Microsoft.NETCore.App', 'Microsoft.AspNetCore.App')


def erwartet(archiv, endung, programm):
    assert archiv.name.endswith(endung), archiv
    ordner = archiv.name.removesuffix(endung)
    return {ordner + '/', *(f'{ordner}/{datei}' for datei in (
        programm, 'kanbanE.beispiel.json', 'LIESMICH.md', 'LICENSE', 'LIZENZEN.md'))}


def pruefe(archiv):
    quelltext = Path(__file__).resolve().parents[2] / 'Source/KanbanE.Web/wwwroot/LIZENZEN.md'
    hinweise = quelltext.read_bytes()
    if archiv.name.endswith('-linux-x64.tar.gz'):
        with tarfile.open(archiv) as paket:
            ordner = archiv.name.removesuffix('.tar.gz')
            mitglieder = paket.getmembers()
            namen = [teil.name + '/' if teil.isdir() else teil.name for teil in mitglieder]
            assert all(teil.isdir() or teil.isfile() for teil in mitglieder)
            assert any(teil.name.endswith('/kanbanE') and teil.mode & 0o111 for teil in mitglieder)
            assert sorted(namen) == sorted(erwartet(archiv, '.tar.gz', 'kanbanE')), namen
            programm = paket.extractfile(f'{ordner}/kanbanE').read()
            pruefe_lizenzbytes(hinweise, paket.extractfile(f'{ordner}/LIZENZEN.md').read(), programm)
            pruefe_laufzeit(programm, 'linux-x64')
    else:
        assert archiv.name.endswith('-win-x64.zip'), archiv
        with zipfile.ZipFile(archiv) as paket:
            namen = paket.namelist()
            assert paket.testzip() is None
            soll = erwartet(archiv, '.zip', 'kanbanE.exe')
            # ZIP verlangt keinen gesonderten Eintrag für ein nicht leeres Verzeichnis.
            if not any(name.endswith('/') for name in namen):
                soll.remove(archiv.stem + '/')
            assert sorted(namen) == sorted(soll), namen
            programm = paket.read(f'{archiv.stem}/kanbanE.exe')
            pruefe_lizenzbytes(hinweise, paket.read(f'{archiv.stem}/LIZENZEN.md'), programm)
            pruefe_laufzeit(programm, 'win-x64')
    print(f'{archiv.name}: Paketinhalt vollständig und ohne Beifang')


def pruefe_lizenzbytes(quelle, datei, programm):
    assert quelle == datei, 'LIZENZEN.md weicht von der Quelle ab'
    # Release veröffentlicht das Einzeldatei-Programm ohne Bundle-Kompression.
    assert datei and datei in programm, 'LIZENZEN.md fehlt bytegleich im Programm'


def pruefe_laufzeit(programm, rid):
    """Das Einzeldatei-Programm trägt runtimeconfig.json und deps.json unkomprimiert in sich."""
    text = programm.decode('latin-1')
    gruppe = re.search(r'"includedFrameworks":\s*\[(.*?)\]', text, re.S)
    assert gruppe, 'includedFrameworks fehlt: Programm ist nicht selbstenthalten'
    enthalten = dict(re.findall(r'"name":\s*"([^"]+)",\s*"version":\s*"([^"]+)"', gruppe.group(1)))
    for name in LAUFZEITEN:
        genutzt = {enthalten.get(name), *re.findall(rf'runtimepack\.{re.escape(name)}\.Runtime\.{rid}/(\S+?)"', text)}
        assert len(genutzt) == 1 and None not in genutzt, f'{name}: uneinheitliche Laufzeit {sorted(map(str, genutzt))}'
        version = genutzt.pop()
        teile = re.fullmatch(r'(\d+)\.(\d+)\.(\d+)', version)
        assert teile, f'{name}: keine Patchversion [{version}]'
        assert tuple(map(int, teile.groups())) >= MINDEST_LAUFZEIT, \
            f'{name} {version} liegt unter dem Mindeststand {".".join(map(str, MINDEST_LAUFZEIT))}'


def laufzeit_bytes(netcore, aspnet, rid='linux-x64'):
    rahmen = ''.join(f'{{"name": "{n}", "version": "{v}"}},' for n, v in zip(LAUFZEITEN, (netcore, aspnet)))
    pakete = ''.join(f'"runtimepack.{n}.Runtime.{rid}/{v}": {{}},' for n, v in zip(LAUFZEITEN, (netcore, aspnet)))
    return f'MZ "includedFrameworks": [{rahmen}] {{{pakete}}}'.encode()


def pruefe_selbst():
    """Jede zu alte oder uneinheitliche Laufzeit muss erkannt werden, der Mindeststand selbst nicht."""
    gut = '.'.join(map(str, MINDEST_LAUFZEIT))
    pruefe_laufzeit(laufzeit_bytes(gut, gut), 'linux-x64')
    nutzlos = ('10.0.0', '10.0.14', '9.0.99', '10.0')
    for alt in nutzlos:
        for netcore, aspnet in ((alt, gut), (gut, alt), (alt, alt)):
            try:
                pruefe_laufzeit(laufzeit_bytes(netcore, aspnet), 'linux-x64')
            except AssertionError:
                continue
            raise SystemExit(f'Laufzeit [{netcore}/{aspnet}] blieb unentdeckt')
    try:
        pruefe_laufzeit(b'MZ ohne Beschreibung', 'linux-x64')
    except AssertionError:
        print(f'Laufzeit-Vertrag: Mindeststand {gut} angenommen, {len(nutzlos) * 3 + 1} zu alte oder fehlende Laufzeiten erkannt')
        return
    raise SystemExit('Programm ohne Laufzeitbeschreibung blieb unentdeckt')


if __name__ == '__main__':
    if sys.argv[1:] == ['--selbst']:
        pruefe_selbst()
    else:
        pruefe(Path(sys.argv[1]))
