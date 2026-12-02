#!/usr/bin/env bash
set -euo pipefail
# Instalar em /usr/local/lib/projectenergy; executar pelo serviço de backup, como root.
# BACKUP_ROOT deve apontar para armazenamento privado; replicar para outro equipamento.
backup_root="${BACKUP_ROOT:-/var/backups/projectenergy}"
was_active=0
restart_if_needed() {
    if [[ "$was_active" == 1 ]]; then
        systemctl start projectenergy.service
    fi
}
trap restart_if_needed EXIT
if systemctl is-active --quiet projectenergy.service; then
    was_active=1
    systemctl stop projectenergy.service
fi
python3 /usr/local/lib/projectenergy/backup-linux.py \
    --data /var/lib/projectenergy/Data \
    --media /var/lib/projectenergy/media \
    --config /etc/projectenergy/host-settings.json \
    --destination "$backup_root"
