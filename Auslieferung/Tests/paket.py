"""Prüft den tatsächlichen Inhalt des gebauten Archivs, nicht den Staging-Ordner."""
from pathlib import Path
import sys
import tarfile
import zipfile


def erwartet(archiv, endung, programm):
    assert archiv.name.endswith(endung), archiv
    ordner = archiv.name.removesuffix(endung)
    return {ordner + '/', *(f'{ordner}/{datei}' for datei in (
        programm, 'kanbanE.beispiel.json', 'LIESMICH.md', 'LICENSE'))}


def pruefe(archiv):
    if archiv.name.endswith('-linux-x64.tar.gz'):
        with tarfile.open(archiv) as paket:
            mitglieder = paket.getmembers()
            namen = [teil.name + '/' if teil.isdir() else teil.name for teil in mitglieder]
            assert all(teil.isdir() or teil.isfile() for teil in mitglieder)
            assert any(teil.name.endswith('/kanbanE') and teil.mode & 0o111 for teil in mitglieder)
        soll = erwartet(archiv, '.tar.gz', 'kanbanE')
    else:
        assert archiv.name.endswith('-win-x64.zip'), archiv
        with zipfile.ZipFile(archiv) as paket:
            namen = paket.namelist()
            assert paket.testzip() is None
        soll = erwartet(archiv, '.zip', 'kanbanE.exe')
        # ZIP verlangt keinen gesonderten Eintrag für ein nicht leeres Verzeichnis.
        if not any(name.endswith('/') for name in namen):
            soll.remove(archiv.stem + '/')

    assert sorted(namen) == sorted(soll), (namen, soll)
    print(f'{archiv.name}: Paketinhalt vollständig und ohne Beifang')


if __name__ == '__main__':
    pruefe(Path(sys.argv[1]))
