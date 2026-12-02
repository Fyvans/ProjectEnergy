#!/usr/bin/env bash
set -uo pipefail
# Apenas leitura. Não instala pacotes, não inicia serviços e não lê segredos.
failures=0
check() {
    if "$@"; then printf 'PASS %s\n' "$*"; else printf 'FAIL %s\n' "$*"; failures=$((failures + 1)); fi
}
check test "$(uname -s)" = Linux
check test "$(uname -m)" = x86_64
for tool in python3 systemctl systemd-analyze curl sha256sum tar getent; do
    check command -v "$tool"
done
if command -v dotnet >/dev/null 2>&1; then
    check test -x /usr/bin/dotnet
    runtimes="$(dotnet --list-runtimes 2>/dev/null)"
    printf '%s\n' "$runtimes"
    if grep -qE '^Microsoft.AspNetCore.App 10\.0\.' <<< "$runtimes" &&
       grep -qE '^Microsoft.NETCore.App 10\.0\.' <<< "$runtimes"; then
        printf 'PASS runtime ASP.NET Core 10 encontrado; confirmar patch de segurança atual\n'
    else
        printf 'FAIL runtime ASP.NET Core 10 em falta\n'; failures=$((failures + 1))
    fi
else
    printf 'FAIL dotnet não instalado\n'; failures=$((failures + 1))
fi
if command -v python3 >/dev/null 2>&1; then
    check python3 -c 'import sys; assert sys.version_info >= (3,10)'
fi
printf '\n--- Recursos ---\n'
free -h 2>/dev/null || true
df -h / 2>/dev/null || true
printf '\n--- SSH e aplicação existentes ---\n'
systemctl is-active ssh.service 2>/dev/null || true
systemctl is-active projectenergy.service 2>/dev/null || true
printf '\nCloudflared: '
command -v cloudflared || printf 'ainda não instalado (não impede teste local)\n'
printf '\nFalhas de pré-requisitos: %s\n' "$failures"
exit "$((failures > 0))"
