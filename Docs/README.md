# Docs — Arquitetura de Contexto MCR

> **Consolidado em:** 16/10/2026
> **Fonte:** `E:\repos\_TXN\MCR\VPS-mcr` (docs Jun–Jul/2026) + `CONTEXT.md` da raiz
> **Projeto base (comparação sob demanda):** `E:\repos\_TXN\MCR\txn-enterprise-mcr`
> **Repo atual:** `E:\repos\_TXN\MCR\mcr`

---

## Índice

| Arquivo | Conteúdo | Quando usar |
|---|---|---|
| [00-CONTEXTO-CONSOLIDADO.md](./00-CONTEXTO-CONSOLIDADO.md) | **Ponto de entrada único** — visão geral, regras críticas, plano de correções | Início de qualquer sessão |
| **01-arquitetura/** | | |
| [ARQUITETURA-MAPA.md](./01-arquitetura/ARQUITETURA-MAPA.md) | Infra Docker, pipeline de request, auth dual, camadas, namespaces | Decisões estruturais |
| [CONTEXTO-PROJETO.md](./01-arquitetura/CONTEXTO-PROJETO.md) | Objetivo, stack, controllers, services, regras de negócio, DB | Visão geral do sistema |
| **02-fluxos/** | | |
| [FLUXOS.md](./02-fluxos/FLUXOS.md) | 16 fluxos detalhados + tabela View→Controller→Service | Rastrear comportamento esperado |
| **03-mapeamento/** | | |
| [CONTROLLERS.md](./03-mapeamento/CONTROLLERS.md) | 63 controllers — status view discovery (🟢🟡🔵) | Corrigir controllers |
| [VIEWS-ORFAS.md](./03-mapeamento/VIEWS-ORFAS.md) | 13 diretórios órfãos (~45 views) + mismatches | Decidir recriar/remover |
| **04-correcoes/** | | |
| [FLUXOS-PERDIDOS.md](./04-correcoes/FLUXOS-PERDIDOS.md) | 9 fluxos perdidos na refatoração, priorizados | Backlog de recriação |
| [DEBITOS-TECNICOS.md](./04-correcoes/DEBITOS-TECNICOS.md) | 20 débitos (🚨críticos→🟢baixos) + checklist corrigido | Correções técnicas |
| [PLANO-CORRECOES.md](./04-correcoes/PLANO-CORRECOES.md) | **Backlog acionável** sintetizado — ordem de execução | Guiar as correções |
| **05-permissoes/** | | |
| [MUDANCAS-PERMISSOES.md](./05-permissoes/MUDANCAS-PERMISSOES.md) | Mudança AND→OR de filtros, tabelas, cenários de teste | Permissões/propostas |
| **06-integracoes/** | | |
| [GOOGLE-MAPS.md](./06-integracoes/GOOGLE-MAPS.md) | DrawingManager descontinuado, pin v3.64, opções | ⚠️ Prazo vencido (ago/2026) |
| [MONITORAMENTO-LAVOURA.md](./06-integracoes/MONITORAMENTO-LAVOURA.md) | Módulo beta — Etapas 1–3 concluídas, STAC INPE | Monitoramento |
| [CBERS-4A-STAC.md](./06-integracoes/CBERS-4A-STAC.md) | Análise coleções CBERS-4A, NDVI, endpoints validados | Dados satélite |
| **07-operacao/** | | |
| [SESSION-CONTEXT.md](./07-operacao/SESSION-CONTEXT.md) | Regras Docker build, EF Core, Razor, rotas, dados teste | Deploy e armadilhas |

---

## Regras de Uso

1. **Precedência de fontes:** código real > comportamento observado > estes docs > specs. Docs têm 3–4 meses — verificar estado atual antes de agir.
2. **Comparação com o legado:** quando precisar comparar com `txn-enterprise-mcr`, pedir as referências específicas ao usuário (não ler o repo inteiro).
3. **Atualização:** ao corrigir item do backlog, marcar status no arquivo correspondente e em `PLANO-CORRECOES.md`.
