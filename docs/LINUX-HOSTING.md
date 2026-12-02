# Mac mini — Linux Mint 21.3, preparação de alojamento

Equipamento confirmado pelo responsável: Macmini6,1, Intel i5-3210M x86_64, 2 cores/4 threads,
8 GB RAM, SSD 480 GB (384 GB livres), Linux Mint 21.3 baseado em Ubuntu 22.04, kernel 5.15, ext4.
Estimativa: adequado a uma única instância de um site institucional com tráfego moderado;
a capacidade real exige teste de carga. GPU e X11 não são necessários ao serviço.

## Estado e limites

### Pacote para transferir sem commit

Existe um empacotador local que inclui a publicação corrigida, diagnóstico de pré-requisitos,
instalador inicial e modelos systemd. Não contém a base de dados nem credenciais do cliente.

```powershell
python scripts/package-linux.py --release artifacts/image-fix-linux-x64 --output artifacts/projectenergy-linux-install.tar.gz
```

Transferir o `.tar.gz` e o respetivo `.sha256` para o Mac mini por SCP, USB ou partilha privada.
Na pasta onde foram recebidos, verificar e extrair sem sudo:

```bash
sha256sum --check projectenergy-linux-install.tar.gz.sha256
tar -xzf projectenergy-linux-install.tar.gz
cd projectenergy-install
bash scripts/preflight-linux.sh
```

O diagnóstico é apenas de leitura. Preparar um ficheiro privado fora do pacote a partir do exemplo,
mantendo preview ativo, indexação/contacto desativados e uma chave HMAC gerada localmente.
O instalador admite apenas instalação inicial, usa SQLite persistente e não substitui serviços/contas existentes:

```bash
bash scripts/install-linux.sh --check /caminho/host-settings.json
sudo bash scripts/install-linux.sh --apply /caminho/host-settings.json
```

`--check` valida sem instalar. `--apply` cria conta/pastas, copia a publicação/configuração e regista systemd,
mas **não inicia nem ativa serviços ou o timer**, nem instala pacotes ou configura DNS/túneis.
Numa instalação nova, ainda é necessário inicializar BD/admin de forma controlada antes de iniciar o serviço.
Se houver dados existentes no Mac mini, fazer inventário e backup antes de qualquer instalação;
não usar o instalador inicial para substituir a instalação anterior.

O pacote pode ser construído sem commit/push. A instalação real continua dependente de acesso ao Mac mini,
permissões sudo e validação dos pré-requisitos nessa máquina.

Preparação na branch local `codex/production-readiness`, sem commit. Esta é a máquina alvo;
os scripts Windows da primeira entrega deixam de ser a opção de instalação.
Não existe ligação SSH/autorização técnica configurada para operar este Mac mini a partir deste chat.
Não foi instalado nem reiniciado qualquer serviço nele. Mantém-se a regra de testar antes de integrar na main.

.NET 10 é disponibilizado para Ubuntu 22.04 através do repositório Canonical backports.
Mint é uma derivada: confirmar instalação e funcionamento localmente, sem assumir suporte formal
idêntico ao Ubuntu. Não misturar feeds Microsoft/Canonical para os mesmos pacotes .NET.

Inventário inicial, apenas leitura, no Mac mini:

```bash
uname -m
dotnet --info
dotnet --list-runtimes
systemctl --version
command -v dotnet python3 cloudflared
df -h
free -h
```

Se .NET não estiver instalado, seguir a documentação Microsoft para Ubuntu 22.04/backports.
Na máquina de execução basta o runtime **ASP.NET Core 10**, não apenas dotnet-runtime.
O SDK e Node são necessários só se também fizerem build neste PC.

## Gerar a release certa

Publicar especificamente para **linux-x64**. A publicação Windows anterior não é um artefacto Linux validado.

```bash
cd src/ProjectEnergy.Web
npm ci
cd ../..
dotnet test ProjectEnergy.slnx -c Release
dotnet publish src/ProjectEnergy.Web/ProjectEnergy.Web.csproj -c Release -r linux-x64 --self-contained false -o artifacts/linux-x64
```

Em Windows, o script `Publish-ProjectEnergy.ps1` passa a aceitar `-RuntimeIdentifier linux-x64`
(valor por omissão). O runtime de destino inclui dependências nativas Linux, incluindo ICU/SQLite.
Build cruzado não confirma execução Linux; testar arranque, idiomas, imagens e publicação no Mac mini.

## Estrutura persistente e permissões

Preparar manualmente após aprovação, usando uma conta de serviço sem login `projectenergy`:

| Caminho | Uso |
|---|---|
| `/srv/projectenergy/releases/<versao>` | Publicação de código |
| `/srv/projectenergy/current` | Symlink para a release ativa |
| `/var/lib/projectenergy/Data` | SQLite, chaves e restantes dados persistentes |
| `/var/lib/projectenergy/media` | Uploads |
| `/var/log/projectenergy` | Logs do Umbraco |
| `/etc/projectenergy/host-settings.json` | Configuração privada, dono root e grupo projectenergy, modo 0640 |
| `/var/backups/projectenergy` | Backups privados, idealmente replicados noutro equipamento |

Na release, ligar `umbraco/Data`, `umbraco/Logs` e `wwwroot/media` aos diretórios persistentes acima.
Assegurar que as pastas não contêm dados antes de as substituir por symlinks; **não apagar pastas
existentes nem dados**. Numa migração, parar a aplicação e copiar/validar dados antes da mudança.
O utilizador projectenergy precisa de escrita nos dados, media, logs e Views para templates editáveis.
Os restantes ficheiros de código devem ser apenas de leitura. Os diretórios persistentes devem existir
antes do arranque; o serviço usa sandbox de filesystem para limitar a escrita.

Copiar o exemplo de configuração privada e preencher domínio, chave HMAC e BD. Não o colocar no Git.
Manter preview ativo e indexação desativada durante os testes. A primeira instalação/admin/conteúdo
deve ser preparada explicitamente, conforme PC-HOSTING.md; o serviço de produção não cria a demo por omissão.

## Serviço systemd

Modelo em `deploy/linux/projectenergy.service`; assume `/usr/bin/dotnet`. Confirmar com `command -v dotnet`
e ajustar se necessário. Instalar em `/etc/systemd/system` apenas depois de preparar diretórios/permissões.

```bash
sudo systemd-analyze verify /etc/systemd/system/projectenergy.service
sudo systemctl daemon-reload
sudo systemctl enable --now projectenergy.service
systemctl status projectenergy.service
journalctl -u projectenergy.service -n 80 --no-pager
curl -i http://127.0.0.1:5134/health/ready
```

O processo arranca sem ambiente gráfico/login e tenta recuperar de falhas. Kestrel escuta apenas loopback.
O backoffice continua acessível apenas localmente nesta entrega; para gerir remotamente é necessário
um acesso privado autenticado. Não libertar `/umbraco` publicamente como solução provisória.

## Tunnel

Usar um túnel permanente e `deploy/linux/cloudflared.example.yml`, substituindo domínio e UUID.
Credenciais em `/etc/cloudflared`, sem as versionar. Instalar cloudflared como serviço pela documentação
oficial e verificar reinício automático. Manter Host público original e HTTPS na Cloudflare.
Não aplicar cache genérica de HTML, formulários ou backoffice.

## Backup diário

Instalar `scripts/backup-linux.py` e `scripts/backup-linux.sh` em `/usr/local/lib/projectenergy`,
propriedade de root, sem escrita pelo utilizador da aplicação. Requer Python **3.10+**, disponível na base Jammy.
Copiar `projectenergy-backup.service` e `.timer` para `/etc/systemd/system`.
O timer propõe 03:10 na **hora local do Mac mini**, com até 5 minutos de variação. Confirmar fuso e janela.

O wrapper para a aplicação, faz backup e volta a iniciá-la apenas se estava ativa antes.
Ocorre indisponibilidade durante o backup; combinar a janela com o cliente. A cópia SQLite usa a API
de backup e verifica integridade; Data/media/configuração e manifesto SHA256 ficam num diretório privado.
Não há eliminação automática de backups nem cifragem nesta entrega. Falta definir retenção e replicação
para outro disco/computador e validar a recuperação real.

Antes de ativar timer, testar manualmente o serviço, validar manifesto e restaurar numa pasta de teste.
`Persistent=true` pode executar um backup atrasado após reinício; considerar esse efeito na disponibilidade.

## Aceitação no Mac mini

- Runtime ASP.NET Core 10 atualizado; arranque da publicação linux-x64.
- PT/EN, imagens e backoffice local; SMTP real quando configurado.
- Serviço recupera após reinício, sem login; PC sem suspensão e com Ethernet preferencialmente.
- Túnel mantém domínio após reinício; testar por outra rede.
- Backup e recuperação reais; monitorizar RAM/CPU/disco e temperatura durante carga.
- Conteúdo final e privacidade continuam a bloquear lançamento. ImageSharp já foi corrigido localmente;
  testar a publicação `artifacts/image-fix-linux-x64` no Mac mini. Ver [IMAGE-SECURITY.md](IMAGE-SECURITY.md).

Referências: [Microsoft — Ubuntu/.NET](https://learn.microsoft.com/dotnet/core/install/linux-ubuntu-install),
[Cloudflare — serviço Linux](https://developers.cloudflare.com/tunnel/features/locally-managed-tunnels/as-a-service/linux/).
