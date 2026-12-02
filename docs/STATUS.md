# Estado do projeto

## Permissão GitHub resolvida — 02/12/2026

Autenticação GitHub CLI autorizada pelo responsável com a permissão workflow.
Workflow Verify publicado na main no commit 2669f20 e execução automática iniciada:
https://github.com/Fyvans/ProjectEnergy/actions/runs/46910968844
As verificações Linux e Windows passaram: testes, imagens HTTP, publicação
e carregamento dos dois artefactos para GitHub Actions concluídos com sucesso.
O bloqueio de publicação descrito abaixo é histórico e está resolvido.

## Publicação no Git autorizada — 02/12/2026

O responsável autorizou o commit e envio das alterações para a main nesta data.
As referências anteriores a trabalho sem commit/push descrevem o estado histórico.
Esta entrega publica código e documentação; não instala a aplicação no Mac mini,
não altera DNS e não ativa SMTP. Os testes manuais e a validação no Linux real
continuam pendentes. Código, testes e documentação publicados no commit 15c6fff;
42 testes passaram em Release. O workflow Verify ficou num commit local separado:
o GitHub recusou publicá-lo porque a ligação OAuth não tem a permissão workflow.
Ainda não há verificação automática desta entrega no GitHub Actions.

## Passo 2 — instalação Linux preparada, acesso pendente

Pacote local `artifacts/projectenergy-linux-install.tar.gz` criado (85 841 938 bytes),
com aplicação linux-x64 corrigida, diagnóstico apenas de leitura, instalador inicial e modelos systemd.
Verificados 3 013 ficheiros e hashes, permissões/LF dos scripts e rejeição de artefactos Windows/segredos.
O instalador é conservador: --check não instala; --apply não substitui instalação existente nem inicia serviços.
Falta o IP/nome do Mac mini, utilizador SSH, autenticação e permissões sudo. Não houve ligação nem instalação
no Mac mini. Não considerar o passo 2 concluído. Sem commit/push e sem alteração da main.

## ImageSharp corrigido localmente — 25/11/2026

Atualizados ImageSharp para 3.2.1 e ImageSharp.Web para 3.3.0, mantendo Umbraco 17.7.1.
Auditoria NuGet da solução: zero vulnerabilidades conhecidas reportadas. Passaram 42 testes unitários
e os testes HTTP de imagem; publicação Linux atualizada. Sem commit/push; main preservada.
Ver [evidência e limites](IMAGE-SECURITY.md). Os bloqueios de ImageSharp descritos no histórico de outubro
abaixo foram resolvidos no código local; falta teste manual do responsável e teste no Mac mini.

## Preparação local em revisão — 26/10/2026

Continuação implementada: secções da homepage por identificador estável e privacidade por idioma.
Testes atualizados: 31 xUnit; 43 verificações HTTP de atualização preservando conteúdo e versões;
12 verificações de instalação nova. Publicação Linux regenerada. Detalhes em [CONTENT-MODEL.md](CONTENT-MODEL.md).

Implementação sem commit em `codex/production-readiness`, numa cópia isolada do chat.
Inclui configuração para PC/Cloudflare Tunnel, contacto SMTP condicionado à aprovação/configuração,
SEO de lançamento, scripts de publicação/arranque/backup e testes. A main mantém `7e0f315`.
Ver [guia de teste](PC-HOSTING.md) e [evidências e limitações](VALIDATION-2026-10-26.md).
Não marcar lançamento como pronto: falta teste manual, ImageSharp, configuração no PC final,
SMTP/privacidade, candidaturas e conteúdo aprovado. O domínio já existe segundo o cliente;
falta confirmar acesso DNS e ligá-lo ao túnel. O plano de 08/10 abaixo é mantido como histórico.

Atualizado a 2026-10-08. O backlog vive nas [issues do GitHub](https://github.com/Fyvans/ProjectEnergy/issues),
organizado por [milestones](https://github.com/Fyvans/ProjectEnergy/milestones) (sprints de 2 semanas).

## Onde estamos

**Fase A (lançamento) — Sprint 0 concluído; Sprint 1 a iniciar.** A base técnica, o CMS, a identidade
visual e as 7 páginas bilingues existem com conteúdo de demonstração. O lançamento está bloqueado por
conteúdo aprovado, dados da empresa e a decisão de alojamento — todos do lado do cliente.

| Sprint | Período | Objetivo | Estado |
|---|---|---|---|
| [Sprint 0 — Fundação](https://github.com/Fyvans/ProjectEnergy/milestone/1?closed=1) | até 9 out. | Base técnica, CMS, marca, pré-visualização | Concluído (5/5) |
| [Sprint 1 — Revisão e bases técnicas](https://github.com/Fyvans/ProjectEnergy/milestone/2) | 12–23 out. | Feedback do cliente, pipeline de pré-visualização no Git, SEO base, decisões | Planeado (0/8) |
| [Sprint 2 — Formulários e ambientes](https://github.com/Fyvans/ProjectEnergy/milestone/3) | 26 out.–6 nov. | Formulários reais, privacidade, staging, CI/CD | Planeado (0/6) |
| [Sprint 3 — Conteúdo final e lançamento](https://github.com/Fyvans/ProjectEnergy/milestone/4) | 9–20 nov. | Conteúdo aprovado, analytics, QA, produção, entrega | Planeado (0/6) |
| [Fase B — Maturidade comercial](https://github.com/Fyvans/ProjectEnergy/milestone/5) | após lançamento | Projetos, certificações, downloads | Backlog (0/3) |

As datas dos sprints são uma proposta; o Sprint 3 só fecha se os bloqueios do cliente forem resolvidos
até ao fim do Sprint 1.

## Revisão do Sprint 0

Entregue:

- Solution .NET 10 LTS com Umbraco 17 LTS, Tailwind e configuração por ambiente (#1, #2).
- Modelo de conteúdo editável PT/EN: página inicial, conteúdo, serviços (disponível/planeado), carreiras, contacto (#2).
- Identidade visual derivada do logótipo; layout responsivo (#3).
- Pré-visualização protegida por palavra-passe e backoffice oculto (#4).
- Análise de opções de alojamento e custos (#5).
- Pré-visualização estática publicada em <https://projectenergy-preview.pages.dev> a partir do Mac mini.

Não entregue / dívida técnica:

- O processo de exportação estática e deploy para Cloudflare Pages não está no repositório (#6).
- Formulários apenas visuais (planeados no Sprint 2).
- `canonical`/`hreflang` relativos na versão estática (#11).

## Impedimentos (dependem do cliente)

| Impedimento | Issue | Bloqueia |
|---|---|---|
| Textos aprovados PT/EN e lista de serviços oferecidos vs. planeados | #8 | #20, lançamento |
| Denominação legal, NIF e contactos | #8 | Rodapé, contacto, #20 |
| Logótipo em SVG / versão horizontal | #8 | Acabamento visual |
| Parecer sobre localização de dados pessoais | #9 | Alojamento, #15, #18, #23 |
| Registo do domínio | #10 | Endereço final, email, #12, #23 |
| Texto da política de privacidade | #16 | Formulários em produção |

## Sprint 1 — compromisso

Prioridade alta: #6 (pipeline de pré-visualização no Git), #7 (revisão com o cliente), #8 (pedido de conteúdos),
#9 (decisão de alojamento). A seguir: #11 (SEO base), #12 (acesso à pré-visualização), #10 (domínios), #13 (branches).

## Definição de pronto

Uma issue só fecha quando:

1. Os critérios de aceitação estão cumpridos.
2. A solução compila e o site corre localmente sem erros.
3. A alteração foi verificada em PT e EN e em mobile.
4. Não há segredos, dados pessoais ou conteúdo confidencial no repositório (o repositório é público).
5. O código está na `main` através de commit ou PR com mensagem clara, e a documentação foi atualizada se necessário.
