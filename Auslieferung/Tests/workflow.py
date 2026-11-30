"""Statischer Vertrag; actionlint prüft separat die Workflow-Syntax."""
from pathlib import Path
import re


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
    schreibrechte = re.findall(r'^\s+(\w[\w-]*): write\s*$', text, re.M)
    assert schreibrechte == ['contents', 'id-token', 'attestations']
    assert re.findall(r'^\s+(\w[\w-]*): write\s*$', release, re.M) == schreibrechte
    aktionen = re.findall(r'\buses:\s*(\S+)', text)
    assert aktionen and all(aktion.startswith('actions/') for aktion in aktionen)

    bescheinigung, veroeffentlichung = release.split('gh release create', 1)
    assert 'uses: actions/attest-build-provenance@' in bescheinigung
    assert 'subject-path:' in bescheinigung
    assert '--verify-tag' in veroeffentlichung and 'SHA256SUMS.txt' in veroeffentlichung
    for archiv in ('linux-x64.tar.gz', 'win-x64.zip'):
        assert archiv in bescheinigung.split('subject-path:', 1)[1]
        assert archiv in veroeffentlichung


if __name__ == '__main__':
    pruefe_workflow(Path('.github/workflows/release.yml').read_text(encoding='utf-8'))
    print('Workflow-Vertrag: Auslöser, Rechte, Wächter, zwei Bescheinigungen und Assets geprüft')
