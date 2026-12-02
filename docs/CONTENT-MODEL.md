# Secções da homepage e atualização de instalações existentes

A homepage deixou de escolher páginas pela sua posição na árvore.
Nas páginas do tipo `contentPage`, o campo **Secção da homepage** tem um identificador partilhado por PT/EN:

| Valor | Destino da secção |
|---|---|
| `about` | Sobre Nós |
| `hseq` | HSEQ |
| `local-content` | Conteúdo Local |

Definir cada identificador numa única página e publicar. A partir daí pode-se alterar o título,
URL e ordenação sem trocar as ligações das secções da homepage.
Uma duplicação do mesmo identificador oculta a ligação dessa secção em vez de selecionar uma página arbitrária.

## Instalação nova

O inicializador cria a propriedade e preenche estes três identificadores nas páginas de demonstração.
Não é necessária configuração adicional para a demonstração inicial.

## Instalação existente

`ContentModelUpgrade.EnsureAsync` verifica se a propriedade existe e só a acrescenta quando falta.
É executado ao arrancar um CMS inicializado, mesmo quando `Site:SeedDemoContent=false`.
Não altera valores das páginas, não cria versões nem publica rascunhos.

Para manter compatibilidade imediata, páginas ainda marcadas como demonstração e sem identificador
podem ser reconhecidas pelos nomes ingleses iniciais `About Us`, `HSEQ` e `Local Content`, se houver uma só correspondência.
Conteúdo real não é associado por nome: definir o campo antes de retirar a marca de demonstração.
Uma página de demonstração já renomeada também deve receber o identificador explicitamente.

Esta é uma migração específica, aditiva e idempotente. Não substitui uma estratégia geral para
migrações destrutivas, transporte de conteúdo entre ambientes ou versionamento de todas as alterações CMS.
Fazer backup antes de instalar qualquer release com alterações do modelo.

## Privacidade por idioma

O formulário usa a política correspondente ao idioma apresentado:

```json
{
  "Contact": {
    "PrivacyApproved": true,
    "PrivacyPolicyUrls": {
      "pt": "/pt/privacidade/",
      "en": "/en/privacy/"
    }
  }
}
```

Estes caminhos são exemplos; não criam páginas nem aprovam o texto legal.
SMTP, destino e `Contact:Enabled` continuam necessários. Sem uma política válida para o idioma,
o respetivo formulário fica indisponível e um POST direto não envia email.
URLs externos, barras invertidas e caracteres de controlo, incluindo codificados, são rejeitados.
O URL único antigo funciona como fallback quando não há uma entrada específica para o idioma.
