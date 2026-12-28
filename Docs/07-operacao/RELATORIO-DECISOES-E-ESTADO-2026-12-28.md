# Relatório de Decisões e Estado — Prêmio sob Auditoria (28/12/2026)

> Consolida as decisões tomadas pelo usuário nas sessões de 28/12/2026 e o estado final validado do sistema.
> Base: relatório "Prêmio sob Auditoria" (contrato COCAMAR) + handoff `RETOMADA-PREMIO-SOB-AUDITORIA.md` + plano refeito (`PLANO-PREMIO-SOB-AUDITORIA.md`).

---

## 1. Decisões tomadas

| # | Decisão | Conteúdo | Quando |
|---|---|---|---|
| D-01 | Executar a **Fase 0** (reconciliação Git) | Versionar o código deployado que vivia só no working tree do servidor (75 arquivos) | Aprovação do plano refeito |
| D-02 | Executar a **Onda 1 completa** | Snapshot do aceite + backfill/dashboard + mascarar homologação + checklist de regressão; Relatório Gerencial (tela) fora desta onda | Aprovação do plano (perguntas ao usuário) |
| D-03 | **Default D2**: valor do snapshot = **digitado no aceite** | Parser pt-BR, aceite sem prêmio válido é recusado, origem marcada por linha | Aprovação do plano (perguntas ao usuário) |
| D-04 | **Deploy em homologação** da Onda 1 | Imagem `local-20261228a`, migration com `SKIP_MIGRATIONS=false` só na 1ª subida + 3 testes funcionais de aceite | Aprovação do plano (perguntas ao usuário) |
| D-05 | **Deploy em produção** da Onda 1 | Dump pré-deploy com hash, mesma imagem/migration, smoke completo | Autorização explícita após validação em homologação |
| D-06 | **Branches**: manter só nas branches | Sem PR e sem merge para a `main` por enquanto (revisão/merge ficam para decisão humana futura) | 28/12/2026 (perguntas ao usuário) |
| D-07 | **Onda 2**: preparar a parte sem-regret | Protótipo do layout Anexo II + extração 3.7 em SQL conferível; tela permanente aguarda gate | 28/12/2026 (perguntas ao usuário) |
| D-08 | **Defaults D1/D5/D9/D13 assumidos** | D1: retirada não sai da base · D5: correção com trilha, congela pós-faturamento · D9: aceite incontestável (só o relatório é contestável) · D13: endosso não altera a base | 28/12/2026 (perguntas ao usuário) |
| D-09 | **Fonte de verdade do código**: servidor na branch | Checkout do servidor atualizado para a branch da Onda 1 (limpo, via bundle); sync manual por tar aposentado | 28/12/2026 (perguntas ao usuário) |

## 2. Como ficou (estado validado em 28/12/2026)

### Infraestrutura

- VPS Hostinger única, prod + homolog no mesmo IP; containers `mcr-api`/`mcr-api-homolog` na imagem **`mcr-api:local-20261228a`**, `mcr-postgres`/`mcr-postgres-homolog` healthy, `mcr-nginx`/`mcr-acme` estáveis.
- `/health` = 200 (prod e homolog); login MVC = 200; deploy segue manual via SSH com dump prévio obrigatório (`REGRESSAO-PRE-DEPLOY.md`).

### Código e Git

- Branches publicadas no GitHub (sem merge — decisão D-06):
  - `feat/reconciliacao-pos-migracao` — código de 23/12 (grade paginada + primeiro acesso), fix de PA e `nginx/custom.conf`.
  - `feat/premio-sob-auditoria-onda1` — snapshot do aceite (migration `AddPremioSnapshotAceite`), parser, dashboard por snapshot, script de máscara, checklist, protótipo + extração 3.7 e este relatório.
- `main` remota intacta em `cd5b71c` (15/12/2026).
- Checkout do servidor limpo na branch da Onda 1 (`.env`/`data/` preservados; composes anteriores arquivados em `/root/mcr-backups/fase0-20261228/checkout-branch/`).
- Workspace oficial: `C:\repos\mcr`. O clone antigo em `E:\Backup\repos\_TXN\MCR\mcr` foi **aposentado** (arquivos e objetos Git corrompidos no disco).

### Banco de dados

- **Snapshot do aceite em produção:** 4/4 aceites com `BACKFILL_DIGITADO`, valores conferidos 1:1 com os textos digitados; subvenções snapshottadas; `sem_valor = 0`.
- **Homologação:** 6/6 aceites com snapshot (valores idênticos aos textos), base Q4/2026 de R$ 127.279,64 na extração.
- **Homologação mascarada:** clientes/beneficiários/segurados/responsáveis com dados sintéticos e imagens anuladas; usuário real anonimizado e bloqueado; usuários de teste preservados (verificação: 0 usuários e 0 CPFs reais restantes).
- **Imutabilidade:** aceite novo sem prêmio válido é recusado; re-aceite com prêmio divergente do snapshot é recusado (validado em homologação, 3/3 testes).

### Onda 2 preparada (sem-regret, decisão D-07)

- `scripts/extracao-3.7-premio-aceite.sql` — detalhe Anexo II + totalizadores (franquia proporcional, excedente, 0,30%, já faturado), testado somente-leitura em homologação (base Q4/2026 R$ 127.279,64) e produção (R$ 73.906,00), com alertas de origem/sem valor.
- `PROTOTIPO-RELATORIO-GERENCIAL.md` — layout, fontes de cada campo, fórmulas e o fluxo 3.7 → validação 7.4 → tela oficial 3.5.

## 3. Pendências (decididas ≠ executadas — próximos passos)

1. **Gate com sócios/jurídico** — D3, D4, D6, D7, D8, D10, D11, D12 e S1–S7 seguem sem resposta; D1/D2/D5/D9/D13 foram assumidas internamente (D-03/D-08) e podem ser revistas se o jurídico divergir (a origem marcada no snapshot preserva a reconciliação).
2. **Tela permanente do Relatório Gerencial + faturamento** — após assinatura e validação do layout (relógio de 60 dias, cláusula 6.6).
3. **Endpoint de correção do snapshot com trilha** (D5) — regra assumida; implementação futura (evento com valor anterior/novo, usuário e justificativa; congela pós-faturamento).
4. **Merge das branches na `main`** — aguarda decisão/revisão humana (D-06); quando ocorrer, atualizar o checkout do servidor a partir do novo estado (hoje as branches são a fonte; acesso de pull do servidor ao GitHub ainda não está configurado — o checkout atual foi feito via bundle).
5. **Backlog técnico separado** (`PLANO-CORRECOES.md`): Data Protection Keys, Google Maps `v=3.64` vencido, testes automatizados, PgBouncer (aguarda aprovação do estudo de viabilidade).

## 4. Execução das decisões (28/12/2026 — continuação)

Decisões D-06…D-09 executadas no mesmo dia, na branch `feat/premio-sob-auditoria-onda1` (sem merge — D-06):

- **Onda 2 completa (D-07):** página `/RelatorioGerencial` + API `api/relatoriogerencial` (Administrador/Corretor) com detalhe Anexo II, totalizadores (franquia proporcional/excedente/0,30% deduzindo já faturado), registro de faturamento por trimestre e **correção do snapshot com trilha** (D5: evento com valor anterior/novo + justificativa; bloqueada quando o trimestre da competência já foi faturado). Migration `AddRelatorioGerencialFaturamentoECorrecoes`.
- **Deploys:** homologação (imagem `local-20261228d`, suíte funcional 11/11 aprovada — página, API, faturamento, correção e bloqueio pós-faturamento) e **produção** (mesma imagem, dump pré-deploy com hash conferido, migration aplicada, tabelas de faturamento/correções vazias, snapshots intactos 4/4, `/health`=200).
- **Servidor na branch (D-09):** checkout atualizado via bundle para o HEAD da branch e `git status` limpo; containers não foram recriados por isso. Chave de pull (read-only) gerada no servidor — **pendente apenas o cadastro manual no GitHub** (Settings → Deploy keys), não há `gh` autenticado neste ambiente; depois do cadastro, trocar o `origin` do servidor para SSH e aposentar o bundle.
- **Gate preparado:** `GATE-SOCIOS.md` consolida as decisões já assumidas e as perguntas restantes (D3/D4/D6–D8/D10–D12, S1–S7) — nenhum envio automático foi feito.
- **Correções de rota:** dois bugs pegos na homologação antes da produção — compilação Razor da view (`RZ1031`/`CS0103`) e persistência da correção sob `NoTracking` global (`AsTracking()`); ambos corrigidos e revalidados.
