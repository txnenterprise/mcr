# PLANO-CORRECOES.md — Backlog Acionável

> **Sintetizado de:** FLUXOS-PERDIDOS + DEBITOS-TECNICOS + VIEWS-ORFAS + CONTROLLERS
> **Ordem de execução proposta.** Marcar ✅ ao concluir. Verificar estado real no código antes de cada item (docs podem estar desatualizados).

---

## Fase 1 — Correções de Baixo Esforço / Alto Impacto 🟢

| # | Item | Esforço | Ref |
|---|---|---|---|
| 1.1 | View discovery dos 4 Page controllers: caminho explícito `return View("~/Views/X/...", model)` — `ProdutosPage`, `PropostasPage`, `ApolicesPage`, `UsuarioPage` | 🟢 | CONTROLLERS §quebrados |
| 1.2 | Remover `CotacaoAgricolaPageController` (duplicata de `CotacaoAgricolaController`) | 🟢 | CONTROLLERS §duplicata |
| 1.3 | Renomear `UsuarioPageController` → `UsuarioController` (corrige 6 views órfãs de uma vez) | 🟢 | FLUXOS-PERDIDOS #2 |
| 1.4 | Swagger só em Development (`app.Environment.IsDevelopment()`) | 🟢 | DEBITOS #12 |
| 1.5 | Remover views de debug em produção: `TestePermissoes/` | 🟢 | MISSING_FLOWS #9 |

## Fase 2 — Infra Crítica 🚨

| # | Item | Esforço | Ref |
|---|---|---|---|
| 2.1 | **Data Protection Keys persistentes** — verificar volume + configurar `PersistKeysToFileSystem` correto; resolve CryptographicException pós-restart | 🟡 | DEBITOS #1 |
| 2.2 | Auditar `@model` de todas as views (padrão: Entity vs ViewModel wrapper) — foco nas views das páginas ativas | 🟡 | DEBITOS #2 |

## Fase 3 — Controllers de Hierarquia de Usuários 🟡

| # | Item | Esforço | Ref |
|---|---|---|---|
| 3.1 | Criar `UsuarioCanalController` (MVC) — views `UsuarioCanal/` existem; reutilizar `IUsuarioService`/`IEstruturaNegocioService` | 🟡 | MISSING_FLOWS #3 |
| 3.2 | Criar `UsuarioPontoAtendimentoController` (MVC) — views `UsuarioPontoAtendimento/` existem | 🟡 | MISSING_FLOWS #4 |

## Fase 4 — Configurações 🟢

| # | Item | Esforço | Ref |
|---|---|---|---|
| 4.1 | Criar `ConfigurationController` (MVC) — views `Configuration/` existem; `IEmailConfigurationService` + `IMicrosoftAdConfigurationService` prontos | 🟢 | MISSING_FLOWS #5 |

## Fase 5 — Modelos / ViewBag Incompletos 🟡

| # | Item | Esforço | Ref |
|---|---|---|---|
| 5.1 | `DashboardDataResponse`/`SubtotalData` duplicados em 2 namespaces — unificar | 🟡 | DEBITOS #9 |
| 5.2 | `BaseController` — implementar logo do parceiro (`ViewData["LogoParceiro"]`) ou remover dependência do layout | 🟡 | DEBITOS #10 |
| 5.3 | Views com ViewBag não populado: `Cliente/Cadastrar` (FaixasRenda, Bancos), `EstruturaNegocio/Index`, `PontoAtendimento/Index` | 🟡 | DEBITOS #11 |

## Fase 6 — Pendência Externa ⚠️

| # | Item | Esforço | Ref |
|---|---|---|---|
| 6.1 | **Google Maps v3.64** — prazo vencido (ago/2026). Validar se API ainda serve; se não, implementar Opção B (wrapper custom polygon drawing ~30 linhas). Leaflet rejeitado pelo usuário | 🟡 | GOOGLE-MAPS |

## Backlog Decisão (não agendar sem pedido do usuário)

| # | Item | Nota |
|---|---|---|
| B.1 | Cotação Multi-Cálculo (`CotacaoController`, 2875 linhas legado) | Decidir: recriar vs remover 7 views órfãs |
| B.2 | `LoginSeguradora` / `Parametrizacao*` (5 dirs, 14 views) / `Relatorio` | Nicho/baixa prioridade |
| B.3 | Débitos baixos: antiforgery nos POSTs, 404 customizado, testes, cache, logging, migrations manuais | DEBITOS #13–20 |

---

## Status

- [ ] Fase 1
- [ ] Fase 2
- [ ] Fase 3
- [ ] Fase 4
- [ ] Fase 5
- [ ] Fase 6
