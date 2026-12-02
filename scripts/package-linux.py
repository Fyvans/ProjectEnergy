"""Empacota a publicação Linux e instruções sem credenciais, dados editoriais ou alterações Git."""
import argparse
import hashlib
import io
import json
from pathlib import Path
import tarfile

ROOT = Path(__file__).resolve().parents[1]
PREFIX = 'projectenergy-install'


def build_package(release: Path, output: Path) -> Path:
    release, output = release.resolve(), output.resolve()
    deps = json.loads((release / 'ProjectEnergy.Web.deps.json').read_text(encoding='utf-8-sig'))
    if not deps['runtimeTarget']['name'].endswith('/linux-x64'):
        raise ValueError('A publicação tem de ser linux-x64.')
    if not {'SixLabors.ImageSharp/3.2.1', 'SixLabors.ImageSharp.Web/3.3.0'}.issubset(deps['libraries']):
        raise ValueError('Regenerar a publicação com a correção de ImageSharp atual.')
    files = {}
    for path in release.rglob('*'):
        if path.is_symlink():
            raise ValueError('Symlinks não são aceites no pacote de código.')
        if not path.is_file():
            continue
        relative = path.relative_to(release).as_posix()
        if relative.startswith(('umbraco/Data/', 'umbraco/Logs/', 'wwwroot/media/')):
            raise ValueError('A publicação contém dados persistentes; regenerar numa pasta limpa.')
        if path.name in ('host-settings.json', 'appsettings.Local.json') or path.suffix in ('.pfx', '.key', '.db'):
            raise ValueError('A publicação contém um ficheiro privado ou base de dados.')
        if path.name.startswith('appsettings.') and path.suffix == '.json' and 'schema' not in path.name:
            def has_secret(value):
                if isinstance(value, dict):
                    return any((key.lower() in ('password', 'unattendeduserpassword', 'hmacsecretkey') and bool(item))
                               or has_secret(item) for key, item in value.items())
                return isinstance(value, list) and any(has_secret(item) for item in value)
            if has_secret(json.loads(path.read_text(encoding='utf-8-sig'))):
                raise ValueError('Configuração da publicação contém um segredo preenchido.')
        files['release/' + relative] = path.read_bytes()
    for folder in ('deploy/linux',):
        for path in (ROOT / folder).iterdir():
            if path.is_file():
                files[path.relative_to(ROOT).as_posix()] = path.read_bytes()
    for relative in ('deploy/host-settings.example.json', 'scripts/preflight-linux.sh',
                     'scripts/install-linux.sh', 'scripts/backup-linux.sh', 'scripts/backup-linux.py',
                     'docs/LINUX-HOSTING.md', 'docs/IMAGE-SECURITY.md'):
        files[relative] = (ROOT / relative).read_bytes()
    for name, content in list(files.items()):
        if name.endswith(('.sh', '.py', '.service', '.timer', '.yml')):
            files[name] = content.replace(b'\r\n', b'\n')
    files['SHA256SUMS'] = ''.join(hashlib.sha256(content).hexdigest() + '  ' + name + '\n'
                                for name, content in sorted(files.items())).encode()
    output.parent.mkdir(parents=True, exist_ok=True)
    if output.exists():
        raise FileExistsError('Não substituir um pacote já preparado.')
    with tarfile.open(output, mode='x:gz', compresslevel=4) as archive:
        for name, content in sorted(files.items()):
            member = tarfile.TarInfo(PREFIX + '/' + name)
            member.size = len(content)
            member.mode = 0o755 if name.endswith(('.sh', '.py')) or name == 'release/ProjectEnergy.Web' else 0o644
            archive.addfile(member, io.BytesIO(content))
    digest = hashlib.sha256(output.read_bytes()).hexdigest()
    output.with_suffix(output.suffix + '.sha256').write_text(digest + '  ' + output.name + '\n', encoding='ascii')
    return output


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--release', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    print(build_package(args.release, args.output))
