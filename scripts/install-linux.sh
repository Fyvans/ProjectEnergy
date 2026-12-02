#!/usr/bin/env bash
set -euo pipefail
# Instalação INICIAL. Por omissão valida apenas; --apply instala sem iniciar serviços.
mode="${1:---check}"
if [[ "$mode" != --check && "$mode" != --apply ]]; then
    printf 'Uso: bash scripts/install-linux.sh [--check|--apply] /caminho/host-settings.json\n' >&2; exit 2
fi
private_config="${2:-}"
bundle_root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd -P)"
release="$bundle_root/release"
[[ -f "$release/ProjectEnergy.Web.dll" && -f "$bundle_root/SHA256SUMS" ]] || {
    printf 'Use o pacote de instalação extraído, não o checkout Git.\n' >&2; exit 1;
}
[[ -n "$private_config" && -f "$private_config" ]] || {
    printf 'Falta o caminho da configuração privada preenchida. Não usar o exemplo por preencher.\n' >&2; exit 1;
}
[[ "$(uname -s)" == Linux && "$(uname -m)" == x86_64 ]] || { printf 'Requer Linux x86_64.\n' >&2; exit 1; }
bash "$bundle_root/scripts/preflight-linux.sh"
(cd "$bundle_root" && sha256sum --check --quiet SHA256SUMS)
python3 - "$private_config" <<'PY'
import base64,json,sys
from pathlib import Path
c=json.loads(Path(sys.argv[1]).read_text())
hosts=c.get('AllowedHosts','')
assert hosts and '*' not in hosts and 'ALTERAR' not in hosts, 'Preencher AllowedHosts sem wildcard/placeholder.'
key=c.get('Umbraco',{}).get('CMS',{}).get('Imaging',{}).get('HMACSecretKey','')
assert len(base64.b64decode(key,validate=True)) >= 64, 'Configurar HMAC privado de pelo menos 64 bytes.'
assert c.get('Site',{}).get('PreviewEnabled',True) is True, 'A primeira instalação deve manter preview ativo.'
assert c.get('Site',{}).get('AllowIndexing',False) is False, 'A primeira instalação não deve ativar indexação.'
assert c.get('Contact',{}).get('Enabled',False) is False, 'Manter contacto desligado durante instalação inicial.'
connection=c.get('ConnectionStrings',{})
assert connection.get('umbracoDbDSN_ProviderName') == 'Microsoft.Data.Sqlite', 'Instalador inicial suporta SQLite local.'
assert connection.get('umbracoDbDSN','').startswith('Data Source=|DataDirectory|/Umbraco.sqlite.db;'), 'Usar SQLite no diretório persistente previsto.'
print('PASS configuração privada validada (sem mostrar valores)')
PY
for path in /etc/systemd/system/projectenergy.service /srv/projectenergy/current /etc/projectenergy/host-settings.json; do
    [[ ! -e "$path" && ! -L "$path" ]] || { printf 'Instalação já existente em %s; não será substituída.\n' "$path" >&2; exit 1; }
done
if getent passwd projectenergy >/dev/null; then
    printf 'Já existe o utilizador projectenergy; rever instalação anterior antes de continuar.\n' >&2; exit 1
fi
printf 'Plano: criar conta de serviço, copiar release/configuração, ligar dados persistentes e registar systemd.\n'
if [[ "$mode" == --check ]]; then
    printf 'CHECK concluído. Nada instalado. --apply executa este plano como root.\n'; exit 0
fi
[[ "$EUID" == 0 ]] || { printf 'Executar --apply com sudo.\n' >&2; exit 1; }
umask 0027
release_id="$(date -u +%Y%m%dT%H%M%SZ)"
target="/srv/projectenergy/releases/$release_id"
[[ ! -e "$target" ]] || { printf 'Diretório de release já existe.\n' >&2; exit 1; }
# Todos os destinos são fixos ou descendentes desta pasta nova; nunca apagar/substituir dados.
useradd --system --user-group --home-dir /var/lib/projectenergy --shell /usr/sbin/nologin projectenergy
install -d -o root -g projectenergy -m 0750 /srv/projectenergy /srv/projectenergy/releases "$target" /etc/projectenergy
install -d -o projectenergy -g projectenergy -m 0750 /var/lib/projectenergy /var/lib/projectenergy/Data /var/lib/projectenergy/media /var/log/projectenergy
cp -a -- "$release/." "$target/"
chown -R root:projectenergy "$target"
find "$target" -type d -exec chmod 0750 {} +
find "$target" -type f -exec chmod 0640 {} +
for relative in umbraco/Data umbraco/Logs wwwroot/media; do
    [[ ! -e "$target/$relative" && ! -L "$target/$relative" ]] || {
        printf 'Release contém estado em %s. Parar e rever; nada será apagado.\n' "$relative" >&2; exit 1;
    }
done
install -d -o root -g projectenergy -m 0750 "$target/umbraco" "$target/wwwroot"
ln -s /var/lib/projectenergy/Data "$target/umbraco/Data"
ln -s /var/log/projectenergy "$target/umbraco/Logs"
ln -s /var/lib/projectenergy/media "$target/wwwroot/media"
chown -R projectenergy:projectenergy "$target/Views"
install -o root -g projectenergy -m 0640 "$private_config" /etc/projectenergy/host-settings.json
ln -s "$target" /srv/projectenergy/current
install -o root -g root -m 0644 "$bundle_root/deploy/linux/projectenergy.service" /etc/systemd/system/projectenergy.service
install -d -o root -g root -m 0755 /usr/local/lib/projectenergy
install -o root -g root -m 0755 "$bundle_root/scripts/backup-linux.sh" "$bundle_root/scripts/backup-linux.py" /usr/local/lib/projectenergy/
install -o root -g root -m 0644 "$bundle_root/deploy/linux/projectenergy-backup.service" "$bundle_root/deploy/linux/projectenergy-backup.timer" /etc/systemd/system/
systemd-analyze verify /etc/systemd/system/projectenergy.service /etc/systemd/system/projectenergy-backup.service /etc/systemd/system/projectenergy-backup.timer
systemctl daemon-reload
printf 'Instalado, sem iniciar/ativar serviços ou timer. Preparar BD/admin e testar antes de enable/start.\n'
