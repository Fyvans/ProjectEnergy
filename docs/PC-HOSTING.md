# Preparação para alojar num PC e testar antes de integrar

**PC final confirmado: Mac mini Intel com Linux Mint 21.3.** Usar [LINUX-HOSTING.md](LINUX-HOSTING.md)
e os modelos `deploy/linux/` para instalação. Os exemplos Windows abaixo ficam como alternativa histórica.

Data: 26/10/2026. Branch local: `codex/production-readiness`, baseada em `7e0f315`.
Estas alterações estão sem commit. Não instalar em produção nem integrar na main antes do teste do responsável.

## Onde testar

O desenvolvimento foi feito numa cópia isolada em:

`C:\Users\Fernando Yvans RL\Documents\ChatGPT\Project Synnergy\ProjectEnergy`

A cópia original em `source/repos/ProjectEnergy` foi preservada. Nesta cópia:

```powershell
dotnet test ProjectEnergy.slnx
dotnet run --project src/ProjectEnergy.Web --launch-profile http
```

Abrir `http://localhost:5134/pt/`, `/en/` e `/umbraco`. A base de dados desta cópia é independente.
Na primeira execução, definir as credenciais de administrador com User Secrets conforme o README.
Não usar dados pessoais reais nos testes. Não copiar palavras-passe para Git, Notion ou mensagens.

Para repetir o teste HTTP com uma BD nova e um servidor SMTP simulado **apenas local**, após build Debug:

```powershell
python scripts/smoke-test.py
```

Este teste cria apenas dados sintéticos em `artifacts/smoke-*`, abre portas temporárias em loopback,
testa as páginas e o contacto, e encerra os processos que criou. Nunca envia email para fora.
Não é um teste visual nem substitui a validação do cliente em mobile.

## Alterações implementadas

- Pré-visualização mantém-se protegida por omissão. `Site:PreviewEnabled=false` liberta o site público.
- `/umbraco` continua bloqueado externamente em ambos os modos. Administração apenas local nesta entrega.
- Cabeçalhos de proxy aceites de loopback, com um salto, antes do redirecionamento HTTPS.
- Chaves Data Protection persistidas em `umbraco/Data/DataProtectionKeys`.
- Chave HMAC removida do ficheiro versionado. Development gera uma chave local ignorada pelo Git;
  Production exige chave na configuração privada. A chave antiga deve ser substituída antes de lançamento.
- `robots.txt`, sitemap XML e canonical/hreflang com a origem pública configurada.
- Indexação requer simultaneamente `PreviewEnabled=false`, `AllowIndexing=true` e uma origem HTTPS.
  Páginas marcadas como demonstração mantêm meta noindex e ficam fora do sitemap.
- Formulário de contacto processado em `/forms/contact`, com antiforgery, validação no servidor,
  consentimento obrigatório, honeypot, limite de 5 pedidos/10 minutos/IP e SMTP com timeout.
- O formulário só aparece quando configuração SMTP, destino, política local e aprovação de privacidade
  estão preenchidos e `Contact:Enabled=true`. Sem isso, a página mostra um aviso de indisponibilidade.
- Sem armazenamento local dos pedidos; email é o destino. Logs e TempData não guardam os campos.
- Endpoint `/health/ready` verifica runtime e existência de conteúdo publicado; não prova SMTP ou DNS.
- Secções da homepage associadas por `sectionRole`, sem depender da ordenação das páginas;
  atualização aditiva de instalações existentes preserva valores e rascunhos.
- Política de privacidade configurável por idioma, com ativação do formulário por PT/EN.
- Workflow de verificação criado para branches codex e PRs. Não faz deploy nem altera main.

## Configuração privada da máquina

Copiar `deploy/host-settings.example.json` para fora do repositório, por exemplo
`C:\ProjectEnergy\private\host-settings.json`. Restringir leitura ao administrador e à conta da aplicação.
Substituir domínio de exemplo; o Notion refere projectenergy.ao, mas o domínio definitivo precisa de confirmação.

Definir `AllowedHosts` com os hosts reais, localhost e loopback. Não usar `*` em produção.
`Site:PublicBaseUrl` contém apenas a origem HTTPS final, sem caminho.
Gerar uma chave HMAC de 64 bytes aleatórios, codificada em Base64, e guardá-la apenas neste ficheiro privado.
O ficheiro é carregado por `PROJECTENERGY_CONFIG`; variáveis de ambiente prevalecem.
Mudanças deste ficheiro exigem reinício; não existe reload dinâmico nesta entrega.

O exemplo usa SQLite para uma instância única. Se for escolhido SQL Server, trocar a connection string,
provider e procedimento de backup. Não ligar vários PCs a cópias independentes da mesma instalação.

Para a primeira instalação numa BD vazia é necessário configurar temporariamente a instalação unattended
e as credenciais do administrador. `Site:SeedDemoContent=true` cria a demonstração nessa BD.
Num ambiente já preparado, manter ambos desativados. Nunca apagar a BD existente para atualizar o código.

SMTP implementado com STARTTLS (normalmente porta 587). Não suporta SMTPS implícito na porta 465.
Confirmar autenticação SMTP suportada pelo fornecedor; esta implementação não inclui OAuth.
Deixar TLS ativo num fornecedor real. A opção sem TLS serve testes locais controlados.
A política indicada por `Contact:PrivacyPolicyUrl` tem de existir e estar aprovada; o código não verifica
se o texto da política cumpre requisitos nem o inventa. O caminho deve ser local (ex.: `/pt/privacidade/`).
Definir `Contact:PrivacyPolicyUrls:pt` e `Contact:PrivacyPolicyUrls:en` com as páginas aprovadas de cada idioma.
Uma entrada em falta/desativada impede o formulário apenas nesse idioma. O campo antigo `PrivacyPolicyUrl`
mantém-se como fallback para configurações anteriores; uma entrada explícita por idioma tem prioridade.

## Publicação e arranque

PowerShell 7, SDK .NET 10 e Node 24 são necessários no PC de build.
O PC de execução precisa do runtime ASP.NET Core 10 atualizado e PowerShell 7.

```powershell
./scripts/Publish-ProjectEnergy.ps1 -OutputPath C:\ProjectEnergy\releases\revisao-01 -RuntimeIdentifier win-x64
./scripts/Start-ProjectEnergy.ps1 -AppRoot C:\ProjectEnergy\releases\revisao-01 -ConfigPath C:\ProjectEnergy\private\host-settings.json
```

O primeiro comando testa e publica numa pasta **nova**; não substitui instalações.
O segundo corre em Production, apenas em `127.0.0.1:5134`.
Para atualizar uma instalação com conteúdo, parar, fazer backup e preservar `umbraco/Data` e `wwwroot/media`
na instalação que vai arrancar. Copiar a BD apenas com a aplicação parada. Fazer a mudança de release
de forma controlada, mantendo a release e o backup anteriores para recuperação. Migrações destrutivas de BD
não são revertidas apenas regressando ao DLL anterior.

Após validação, `Register-ProjectEnergyStartup.ps1` pode registar arranque no Agendador de Tarefas Windows.
Não foi executado nesta entrega. Usar primeiro `-WhatIf` e executar o registo como administrador.
A tarefa corre como LOCAL SERVICE, sem palavra-passe, e não depende do login do utilizador.
Antes de a iniciar, conceder à conta leitura/execução na publicação, no script e na configuração privada,
e modificação nas pastas de dados, logs, media e índices locais de que Umbraco necessita.
Validar permissões de `Views` para o comportamento de templates do CMS, sem dar escrita a outros utilizadores.
O caminho dos scripts tem de ser permanente; não mover o checkout depois de registar a tarefa.
O registo não liga a tarefa de imediato nem altera permissões automaticamente.

## Cloudflare Tunnel e domínio .ao

1. Confirmar domínio e acesso DNS, preservando MX/TXT e restantes registos de email.
2. Criar túnel permanente na conta Cloudflare do cliente e rota para `http://127.0.0.1:5134`.
3. Configurar host público real: não substituir o Host por localhost. `deploy/cloudflared.example.yml`
   mostra uma configuração local equivalente; o dashboard também pode gerir a rota.
4. Instalar o conector como serviço no PC de alojamento e verificar arranque após reinício.
5. Exigir HTTPS na Cloudflare, não fazer cache de `/umbraco`, `/forms`, `/health` nem respostas autenticadas.
   Nesta entrega não ativar regras genéricas de cache de HTML, pois contacto contém tokens e estado por sessão.
6. Confirmar o esquema HTTPS que chega ao .NET e testar a partir de uma rede externa.

Não há túnel real, DNS, serviço ou conta Cloudflare configurados nesta entrega.
O middleware não confia num cabeçalho Cloudflare Access isolado para abrir o backoffice.
Se o cliente precisar de administração remota, desenhar e testar acesso autenticado próprio
(por exemplo rede privada/VPN), preservando o bloqueio público atual.

## Backup e recuperação

O script desta entrega suporta **backup offline de SQLite**, não alta disponibilidade:

```powershell
# Parar a aplicação/tarefa antes deste comando.
./scripts/Backup-ProjectEnergy.ps1 -AppRoot C:\ProjectEnergy\releases\revisao-01 -BackupRoot D:\ProjectEnergyBackups -ConfigPath C:\ProjectEnergy\private\host-settings.json -AppStopped
```

Inclui dados SQLite (WAL/SHM se existirem), chaves Data Protection dentro de Data, media,
configuração privada e manifesto SHA256. Tem de ser guardado numa pasta restrita e num segundo dispositivo
protegido; não é um arquivo cifrado. Não colocar backups no Git, no diretório público ou no Notion.
Para restaurar, com a aplicação parada, verificar hashes e copiar Data e media para uma instalação compatível,
e recuperar a configuração privada. Validar login, páginas e ficheiros antes de redirecionar tráfego.
Falta agendar a rotina na máquina final, definir retenção, testar restauração e prever tempo de indisponibilidade.

## Bloqueios antes de produção

- Validação manual do responsável, seguida de autorização para commit e integração na main.
- Credenciais/destino de email e política de privacidade aprovados; teste com fornecedor real.
- Candidaturas/CV continuam desativadas: falta armazenamento privado, análise dos ficheiros e retenção acordada.
- Confirmação do PC/sistema operativo, domínio final, Cloudflare/DNS e disponibilidade permanente.
- Conteúdo real PT/EN, dados legais, imagens e validação de acessibilidade/mobile.
- Planeamento das futuras migrações do modelo CMS; já existe atualização aditiva para sectionRole,
  preservando conteúdo e rascunhos. Ver [CONTENT-MODEL.md](CONTENT-MODEL.md).
- Administração remota do cliente, permissões e formação.
- Dependências de imagem corrigidas localmente em 25/11: ImageSharp 3.2.1 e Web 3.3.0,
  sem advisories reportados pela auditoria da solução. Ver [IMAGE-SECURITY.md](IMAGE-SECURITY.md).
  Falta confirmar o fluxo editorial manual e o arranque no Mac mini.
- Atualizar runtime do PC e verificar os advisories mesmo após os overrides patch de MessagePack/PKCS/XML.
- Monitorização externa, backups agendados e recuperação real na máquina final.

Referências: [proxy ASP.NET Core](https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0),
[Cloudflare Tunnel](https://developers.cloudflare.com/tunnel/),
[ImageSharp advisory](https://github.com/advisories/GHSA-jjfr-hcj7-qf5w).
