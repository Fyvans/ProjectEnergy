"""Backup privado; wrapper systemd para a aplicação antes de copiar media e dados."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import shutil
import sqlite3


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def backup(data: Path, media: Path, config: Path, destination: Path) -> Path:
    data, media, config, destination = (p.resolve() for p in (data, media, config, destination))
    for source in (data, media, config.parent):
        if destination == source or source in destination.parents:
            raise ValueError("Destino do backup tem de ficar fora dos diretórios de origem.")
    database = data / "Umbraco.sqlite.db"
    if not database.is_file() or not config.is_file():
        raise FileNotFoundError("Base SQLite ou configuração privada em falta.")
    destination.mkdir(parents=True, exist_ok=True, mode=0o700)
    target = destination / datetime.datetime.now(datetime.timezone.utc).strftime("%Y%m%dT%H%M%S%fZ")
    target.mkdir(mode=0o700)
    # Não copiar ficheiros SQLite/WAL à força. A API produz uma fotografia consistente.
    shutil.copytree(data, target / "Data", ignore=shutil.ignore_patterns("Umbraco.sqlite.db*"))
    with sqlite3.connect(database.as_uri() + "?mode=ro", uri=True) as source_db:
        with sqlite3.connect(target / "Data/Umbraco.sqlite.db") as backup_db:
            source_db.backup(backup_db)
            if backup_db.execute("PRAGMA integrity_check").fetchone()[0] != "ok":
                raise RuntimeError("A verificação de integridade da cópia falhou.")
    if media.is_dir():
        shutil.copytree(media, target / "media")
    shutil.copy2(config, target / "host-settings.json")
    manifest = [{"file": path.relative_to(target).as_posix(),
                 "sha256": sha256(path)}
                for path in sorted(target.rglob("*")) if path.is_file()]
    (target / "manifest.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    return target


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for option in ("data", "media", "config", "destination"):
        parser.add_argument("--" + option, type=Path, required=True)
    args = parser.parse_args()
    print(backup(args.data, args.media, args.config, args.destination))
