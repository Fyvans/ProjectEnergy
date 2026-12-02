# Validação da preparação de produção — 26/10/2026

## Atualização: secções estáveis e privacidade bilingue

- Testes xUnit ampliados para **31/31**: reordenação/renomeação, duplicação de identificadores,
  compatibilidade da demonstração anterior e políticas PT/EN, incluindo rejeição de URLs perigosos.
- **43/43 verificações HTTP** numa cópia da base sintética anterior: migração acrescenta sectionRole,
  ligações corretas PT/EN, política correspondente no formulário, envios simulados e controlos existentes.
- Comparação antes/depois das tabelas de versões de conteúdo/documentos e valores: **sem alterações**.
- Instalação nova: **12/12 verificações**, incluindo criação/preenchimento dos três identificadores.
- Novo arranque numa base já migrada: **12/12 verificações**, sem duplicar a propriedade ou alterar valores/versões.
- Publicação linux-x64 regenerada com sucesso. Não executada no Mac mini.
- A primeira compilação desta continuação encontrou uma assinatura incorreta de API e um DLL bloqueado
  por teste iniciado antes da compilação terminar; corrigido e encerrada essa instância sintética.
  Os resultados acima são das execuções finais aprovadas, não dessas tentativas iniciais.

Ver [CONTENT-MODEL.md](CONTENT-MODEL.md). A migração específica não substitui a estratégia geral de migrações.
ImageSharp continua com os avisos já registados e bloqueia a exposição pública sem resolução/validação.
Main e base original preservadas; sem commit/push.

Base: `7e0f315`. Trabalho local sem commit em `codex/production-readiness`.
Não existe commit/PR destas alterações. A main local e remota mantêm `7e0f315`.

## Resultados automáticos

| Verificação | Resultado | Limite da evidência |
|---|---|---|
| Build C# e Tailwind | Passou | Não valida configuração da máquina final |
| Testes xUnit Debug e Release | 20/20 em cada configuração | Middleware e lógica de formulário; SMTP simulado |
| HTTP com SQLite nova | 33/33 | 14 páginas PT/EN, CSS, proxy HTTPS, readiness, robots, antiforgery, formulário PT/EN e limite de pedidos |
| Publicação Release | Passou | Artefacto local em `artifacts/review-release`; sem deploy |
| Arranque do artefacto em Production | 13/13 | Configuração privada e dados sintéticos; modos preview/público, backoffice bloqueado, contacto desativado sem configuração real, robots/sitemap |
| Scripts PowerShell | 4 ficheiros sem erros de sintaxe | Publicação e registo de tarefa também verificados com WhatIf; tarefa não instalada |
| Backup SQLite offline | Passou | Fixture sintética: manifesto SHA256, BD legível após cópia, media e configuração; não é recuperação do PC final |
| npm audit após npm ci | 0 vulnerabilidades reportadas | Dependências Node do lockfile |
| Auditoria NuGet da aplicação | Pendência: ImageSharp 3.1.12, cinco advisories | Impede considerar a solução pronta para exposição pública |
| git diff --check | Passou | Sem commit ou push |

O teste HTTP inicialmente encontrou a página transitória do instalador antes de a criação de conteúdo terminar.
O teste foi ajustado para aguardar a homepage com a navegação completa, e a execução final passou.
As evidências JSON/logs são locais em `artifacts/`; não incluir esses diretórios no Git ou no Notion.

## Correções de dependências

Foram fixadas referências patch: MessagePack 3.1.9 e System.Security.Cryptography.Pkcs/Xml 10.0.13.
O restore mantém um aviso NU1510 para a referência explícita a XML, disponível também no framework.
Estas referências não substituem a atualização do runtime .NET do PC de alojamento.
ImageSharp não foi elevado automaticamente a 4.1.2: a compatibilidade major com Umbraco/ImageSharp.Web
e os fluxos de imagens/backoffice precisam de validação própria.

## Aceitação ainda necessária

- Teste manual do responsável antes de qualquer commit/integração na main.
- Revisão visual PT/EN, mobile, teclado/leitor de ecrã e textos finais.
- SMTP real com remetente e destinatário aprovados; política publicada e configuração do formulário.
- Candidaturas/CV, migrações CMS e eliminação da dependência da ordem da árvore na homepage.
- PC final, DNS/túnel, arranque após reinício, permissões, backups agendados e restauração real.
- Acesso administrativo remoto do cliente ainda por implementar; nesta entrega só há administração local.
- Workflow GitHub escrito mas não executado remotamente, pois não houve commit/push.

Guia de teste e instalação: [PC-HOSTING.md](PC-HOSTING.md).

## Adaptação ao Mac mini Linux confirmado pelo responsável

Gerada publicação `linux-x64` em `artifacts/linux-x64`; deps.json confirma esse runtime target.
Backup Linux: sintaxe compatível com Python 3.10, SQLite íntegra, manifesto SHA256, cópia de media/configuração
e rejeição de destino dentro da origem verificados com dados sintéticos. Bash validado com `bash -n`.
Preparados serviço systemd, timer de backup e configuração de cloudflared Linux.
Sem systemd/Linux em execução nesta sessão: unidades, permissões, reinício e runtime no Mac mini
ainda não foram validados. O workflow passou a prever verificação em Windows e Ubuntu 22.04,
mas não correu remotamente (sem commit/push). Guia: [LINUX-HOSTING.md](LINUX-HOSTING.md).
