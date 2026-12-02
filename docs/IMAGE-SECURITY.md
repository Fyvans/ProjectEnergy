# ImageSharp — correção e verificação de 25/11/2026

**Resolvido no código local:** a auditoria NuGet da aplicação e dos testes não reporta vulnerabilidades
conhecidas com o grafo abaixo. Não houve commit, push, merge ou instalação no Mac mini.

## Versões efetivamente usadas

| Componente | Antes | Agora |
|---|---|---|
| Umbraco CMS | 17.7.1 | 17.7.1, preservado |
| SixLabors.ImageSharp | 3.1.12 | 3.2.1 |
| SixLabors.ImageSharp.Web | 3.2.0 | 3.3.0 |

As versões são fixadas em `Directory.Packages.props` com Central Package Transitive Pinning.
Continuam a ser dependências transitivas do adaptador oficial de imagem Umbraco; não foi substituído
o adaptador, nem desativada a assinatura HMAC, nem suprimido qualquer advisory.
O projeto passa a tratar NU1901–NU1904 como erros e a auditar todas as dependências.

A versão 3.2.1 foi publicada em 24/11/2026 e inclui correções de segurança na linha 3.
Foi possível manter a linha major existente; a avaliação de outubro, que apontava para uma mudança
major, fica ultrapassada por esta opção mais recente e pelos testes efetuados agora.
Referência: [release oficial 3.2.1](https://github.com/SixLabors/ImageSharp/releases/tag/v3.2.1).

## Evidência

- **42/42 testes xUnit Release**, incluindo os 31 testes anteriores e 11 testes de imagens.
- PNG/JPEG/WebP/TIFF: leitura de dimensões pelo `ImageSharpDimensionExtractor` oficial do Umbraco.
- Orientação EXIF de fotografia JPEG, recorte e conversão com leitura do resultado.
- TIFF fax válido de 1x1 pixel codificado e descodificado (regressão sem payload malicioso).
- URLs de recorte produzidos pelo `ImageSharpImageUrlGenerator` oficial, com HMAC.
- **11/11 verificações HTTP de imagem** na aplicação, com SQLite e imagem sintéticas isoladas.
- **11/11 verificações equivalentes no artefacto Windows publicado em Production**.
- Por HTTP: original 64x40, miniatura 16x10, recorte 16x16, WebP/JPEG, cache, rejeição de URL
  adulterado/sem assinatura, carregamento do shell do backoffice local, bloqueio externo e readiness.
- Publicação `linux-x64` gerada; deps.json confirma ImageSharp 3.2.1 e Web 3.3.0.
- Auditoria NuGet dos **dois projetos: zero vulnerabilidades conhecidas reportadas** na data da verificação.

Os dados de teste são sintéticos; não houve envio de emails reais nem uso dos dados do cliente.
O teste de EXIF foi corrigido para preencher o perfil antes de o atribuir, conforme a validação
mais rigorosa da biblioteca; o erro inicial era na construção da fixture, não no adaptador.

Artefactos locais mais recentes:

- `artifacts/image-fix-linux-x64`: publicação para transferir/testar no Mac mini.
- `artifacts/image-fix-win-x64`: publicação usada na verificação local de Production.
- `artifacts/imagesharp-audit-final.json`: auditoria da solução.
- `artifacts/smoke-20261125-*/results.json`: resultados dos testes HTTP.

As publicações anteriores, em pastas diferentes, não devem ser usadas como evidência desta correção.
Ficheiros de `artifacts/` não são versionados. O workflow CI recebeu o teste HTTP de imagens em Windows
e Ubuntu, mas só poderá correr no GitHub depois de um push autorizado da branch.

## Como repetir

```powershell
dotnet test ProjectEnergy.slnx -c Release
dotnet list ProjectEnergy.slnx package --vulnerable --include-transitive
python scripts/smoke-test.py --images-only --configuration Release
```

Para testar um artefacto Windows local, com configuração Production e base sintética:

```powershell
python scripts/smoke-test.py --images-only --published artifacts/image-fix-win-x64
```

O script cria a sua própria base, credenciais temporárias, imagem e porta local. Encerra o processo
no final e remove apenas a imagem/pasta temporária que criou. Não apontar este teste a uma instalação ativa.

## Limites

Não equivale a afirmar ausência de todas as vulnerabilidades: a auditoria depende dos advisories publicados.
Não foi operado o Mac mini nem testado o carregamento autenticado de ficheiros através da interface
do editor. A compatibilidade testada inclui os componentes de imagem usados pelo CMS, a pipeline HTTP,
o arranque do shell do backoffice e os limites de acesso. Continuam necessários o teste editorial manual
e a aceitação na máquina Linux antes de lançamento.
O aviso NU1510 da referência explícita a XML continua a ser um aviso não relacionado com ImageSharp;
não foram ocultados avisos de segurança para obter builds verdes.
