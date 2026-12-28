# Protótipo — Relatório Gerencial MCR (Onda 2 sem-regret)

> Preparado em 28/12/2026 a partir do relatório "Prêmio sob Auditoria" (contrato COCAMAR, Anexo II).
> Este documento é o **layout/cálculo de referência** para a tela permanente da Onda 2 e para a extração
> provisória da cláusula 3.7 (`scripts/extracao-3.7-premio-aceite.sql`, somente leitura, testada em homologação e produção).
> A tela definitiva depende do gate de decisões (assinatura + layout validado em 10 dias úteis, cláusula 7.4).

## 1. Base de cálculo (decisões já tomadas)

| Regra | Valor adotado | Origem |
|---|---|---|
| Base = prêmio **total do aceite** (snapshot decimal imutável) | `PropostaStatusAceita.PremioTotalSnapshot` | Onda 1 (em produção desde 28/12/2026) |
| Default de origem do snapshot | Valor **digitado** no aceite (parser pt-BR); backfill marcou `BACKFILL_DIGITADO`/`BACKFILL_CALCULADO` | Decisão D2 (usuário, 28/12/2026) |
| Competência = mês/trimestre do **aceite** (America/Sao_Paulo) | `DataStatus` convertida de UTC | Cláusula 3.3 |
| **D1** — retirada do aceite em trimestre não faturado | **Não sai da base** (congela no aceite) | Recomendação assumida pelo usuário (28/12/2026) |
| **D13** — endosso posterior | **Não altera a base** | Recomendação assumida pelo usuário (28/12/2026) |
| **D5** — prêmio errado no aceite | Correção com trilha (evento + justificativa), **congela após o faturamento do trimestre** | Recomendação assumida pelo usuário (28/12/2026) — endpoint de correção é item futuro da Onda 2/3 |
| **D9** — contestação | Só contra o próprio relatório (3.6); valor do aceite é a fonte | Recomendação assumida pelo usuário (28/12/2026) |

Consequência prática para a extração: eventos posteriores ao aceite (recusa, cancelamento, endosso, sinistro, apólice) **não** entram no cálculo; um aceite por proposta (o primeiro) define a base.

## 2. Layout detalhe (Anexo II.1 — um campo por proposta aceita)

| Campo do relatório | Fonte no MCR |
|---|---|
| Nº da proposta | `PropostaStatusAceita.NumeroProposta` (fallback: `PropostaId`) |
| Ponto de Atendimento | `Propostas.PontoAtendimentoId → PontosAtendimento.NomeFantasia` |
| Usuário do aceite | `PropostasStatus.UsuarioId → AspNetUsers.Name` |
| Seguradora | 1º produto da proposta (`PropostasProdutos.Opcao` → `Seguradoras.NomeFantasia`) |
| Cultura / Safra | `Propostas.CulturaId → Culturas.Nome` · `Safras.Descricao + AnoReferencia` |
| **Prêmio total no aceite** | `COALESCE(PremioTotalSnapshot, soma calculada)` + coluna de origem para auditoria |
| Subvenção federal/estadual (snapshot) | `SubFederalSnapshot` / `SubEstadualSnapshot` |
| Data da cotação | `Propostas.DataCotacao` |
| Status atual | `Propostas.Status` |
| Data do aceite | `PropostasStatus.DataStatus` (America/Sao_Paulo) |
| Histórico | contagem de status / timeline da proposta (tela permanente) |

## 3. Totalizadores (trimestrais, cláusula 3.3/3.4/3.6)

```
base_trimestre        = Σ prêmio_base dos aceites com competência no trimestre
base_acumulada_ano    = Σ prêmio_base dos aceites de jan/ano até o fim do trimestre
franquia_proporcional = R$ 5.000.000 × (meses até o fim do trimestre / 12)     # 3.4 (período incompleto proporcional)
excedente_acumulado   = max(base_acumulada_ano − franquia_proporcional, 0)
remuneração_acumulada = excedente_acumulado × 0,30%
remuneração_trimestre = remuneração_acumulada − já_faturado_anterior          # 3.6
```

- `já_faturado_anterior`: parâmetro/registro manual por trimestre (decisão D8 — na tela permanente será aba de faturamento; na extração 3.7 é parâmetro editável no SQL).
- Alertas da extração: `qtd_sem_valor` (aceites sem snapshot nem cálculo — nunca devem existir após a Onda 1 para aceites novos) e coluna `origem_base` divergente de `DIGITADO`/`BACKFILL_DIGITADO` (revisar caso a caso).

## 4. Fluxo de uso

1. **Antes da validação do layout (3.7):** rodar `extracao-3.7-premio-aceite.sql` (ajustar ano/trimestre/`ja_faturado_anterior` no CTE `params`), exportar o detalhe + totais e conferir com o cliente.
2. **Validação (7.4):** layout entregue → 10 dias úteis → silêncio aprova.
3. **Tela permanente (fonte oficial, 3.5):** mesma consulta parametrizada por trimestre/ano, com filtros de PA/usuário/seguradora apenas como recorte visual (nunca alteram a base), registro de geração (quem/quando) para a contestação de 5 dias úteis (3.6) e aba de faturamento para alimentar `já_faturado`.
4. **Correção (D5):** endpoint futuro de correção do snapshot grava evento com valor anterior/novo, usuário e justificativa; após o faturamento do trimestre a correção é bloqueada.

## 5. Fora do protótipo (depende do gate)

- Tela/Razor e exportações oficiais (CSV/PDF) — Onda 2 após assinatura/validação do layout.
- Conciliação com relatórios das seguradoras (Etapa 4 do relatório original) — proposta comercial à parte (2.3).
