# Plano de Execução das Decisões — Prêmio sob Auditoria (28/12/2026)

> Sequência de execução das decisões D-06…D-09 do `RELATORIO-DECISOES-E-ESTADO-2026-12-28.md`.
> Branch de trabalho: `feat/premio-sob-auditoria-onda1` (sem merge para `main` — decisão D-06).

## WP1 — Onda 2: Relatório Gerencial permanente + faturamento

- Entidades: `RelatorioGerencialFaturamento` (ano/trimestre/valor/observação/usuário/data) e `PropostaAceiteCorrecao` (trilha D5).
- Service `IRelatorioGerencialService`: detalhe Anexo II + totalizadores (franquia proporcional, excedente, 0,30%, já faturado), registro de faturamento (soma por trimestre) e correção de snapshot com trilha (bloqueada se o trimestre da competência já tiver faturamento).
- API `api/relatoriogerencial` (GET detalhe/totais, POST faturamento, POST correções) — roles Administrador/Corretor.
- Migration EF aditiva (`AddRelatorioGerencialFaturamentoECorrecoes`) com backfill nulo (tabelas novas).

## WP2 — Frontend `/RelatorioGerencial`

- Filtro ano/trimestre, cards/tabela de totais, tabela detalhe Anexo II, formulário de faturamento (com lista do ano) e correção inline por linha (valor + justificativa).
- Item de menu em `_Layout.cshtml` (`menu-permission="Administrador, Corretor"`), ao lado de Usuários.

## WP3 — Validação e deploy

1. Build local Release (0 erros).
2. Deploy **homologação**: dump prévio → imagem nova → migration (`SKIP_MIGRATIONS=false` só na 1ª subida) → smoke: página carrega, totais Q4/2026 conferem com a extração SQL (homolog R$ 127.279,64), registrar faturamento de teste, corrigir prêmio de teste (trilha gravada) e bloqueio de correção em trimestre faturado.
3. Deploy **produção**: dump fresco + hash → mesma imagem → migration → smoke somente-leitura (página/totais/lista; nenhum dado de teste em produção).
4. Atualizar checkout do servidor para o novo HEAD da branch (bundle) e conferir `git status` limpo.

## WP4 — Gate para sócios (documento)

- `GATE-SOCIOS.md`: D1–D13 com recomendação + decisões já assumidas internamente (D1/D2/D5/D9/D13) e perguntas S1–S7 — pronto para o usuário enviar (nenhum envio automático).

## WP5 — Pull do servidor ao GitHub

- Gerar chave ed25519 de deploy (read-only) no servidor e publicar a chave pública.
- Ponto pendente do usuário: adicionar a chave em GitHub → Settings → Deploy keys (não há `gh` autenticado neste ambiente).
- Após a adição: trocar `origin` do servidor para SSH com essa chave, testar `git ls-remote`/fetch e aposentar o bundle.

## Rollback

- Código: voltar tag anterior (`local-20261228a`) no `.env`; tabelas novas são aditivas (podem permanecer sem uso).
- Dados: dumps pré-deploy em `/root/mcr-backups/fase0-20261228/` + cópia local em `.acessos/backups-fase0-20261228/`.
