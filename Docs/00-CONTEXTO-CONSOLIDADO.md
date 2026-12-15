# 00 — Contexto Consolidado MCR

> **Ponto de entrada único.** Atualizado: 16/10/2026
> Fontes: docs de `E:\repos\_TXN\MCR\VPS-mcr` (Jun–Jul/2026) + `CONTEXT.md` da raiz.
> Docs têm 3–4 meses de idade — **código real > docs** (Ordem de Autoridade).

---

## 1. Mapa de Repositórios

| Diretório | Papel |
|---|---|
| `E:\repos\_TXN\MCR\mcr` | **Repo atual** — este projeto (dois deploys VPS: MCR + Cocamar) |
| `E:\repos\_TXN\MCR\VPS-mcr` | Working copy deploy VPS MCR + documentação de contexto (fonte destes docs) |
| `E:\repos\_TXN\MCR\VPS-cocamar` | Working copy segundo deploy VPS |
| `E:\repos\_TXN\MCR\txn-enterprise-mcr` | **Projeto base legado** — comparação sob demanda (usuário passa refs; não ler inteiro) |

## 2. Deploy / Infra

- **VPS:** `217.216.89.186` (root) | Domínio: `mcr.cocari.txnenterprise.com.br`
- **Docker:** `docker compose -f /opt/mcr/docker-compose.yml` — containers: `mcr-api`, `mcr-postgres`, `mcr-nginx`
- **Stack:** nginx (80/443) + acme-companion (Let's Encrypt) + mcr-api (.NET 7) + PostgreSQL 15 (`txn_mcr`)

### Regras críticas de deploy
1. `docker compose build --no-cache` pode produzir DLL antiga — sempre verificar com `strings /app/MCR.API.dll | grep -c 'palavraChave'` após rebuild
2. Build falhou silenciosamente → copiar DLL manualmente via container SDK (ver [SESSION-CONTEXT](./07-operacao/SESSION-CONTEXT.md))
3. **SEMPRE** copiar `Views/X/Components/*` → `Views/Shared/Components/*` após rebuild
4. **SEMPRE** deploy `.min.js` além de `.js` (Produção carrega `.min.js`)

## 3. Arquitetura (resumo)

- **Backend:** .NET 7, ASP.NET Core MVC + WebAPI | **ORM:** EF Core 7 + Npgsql, `NoTracking` padrão
- **Auth:** Identity + JWT — Policy Scheme `IdentityOrJwt` (Cookie MVC / Bearer API)
- **Frontend:** Razor + jQuery + Bootstrap 5 + Select2 + SweetAlert2 + DataTables
- **Único DbContext:** `DbContextMCR` (herda `IdentityDbContext<UsuarioEntity, IdentityRole<Guid>, Guid>`)
- **Padrão:** Page Controllers (Views) + API Controllers (`api/` plural kebab-case) + Services (Interface/Impl, DI Scoped ~30)
- **Entities:** `XxxEntity` com `Id (Guid)` + `[NotMapped] Sucesso/Mensagem/TotalItems/TotalPages`
- **Migrations:** automáticas no startup (`db.Database.Migrate()`)
- **Sem:** cache, background jobs, testes, logging estruturado (só `Console.WriteLine`)
- Contagem: Page Controllers 🟢 22 | 🟡 4 | 🔵 1 | API 36 → **total 63**

Detalhes: [ARQUITETURA-MAPA](./01-arquitetura/ARQUITETURA-MAPA.md) | [CONTEXTO-PROJETO](./01-arquitetura/CONTEXTO-PROJETO.md)

## 4. Regras Críticas de Código

- **AmbiguousMatchException:** `[Route("X")]` na classe → TODAS actions com `[HttpGet("Nome")]` explícito
- **EF Core:** NÃO `ILike` com listas em memória (usar `.ToLower() ==`); NÃO `Include` em `[NotMapped]`; FK: `[ForeignKey(nameof(Nav))]` na propriedade FK, NUNCA na navigation; NUNCA dois `[ForeignKey]` na mesma propriedade
- **Parâmetros:** JS envia GUIDs como string → ViewComponents usam `string propriedadeId`; `PropostasCadastrarDTO.PropostaId` é `Guid?`
- **Razor:** `@section Scripts` em view de ViewComponent NÃO renderiza no layout; `asp-for` sem prefixo `Model.`

## 5. Permissões e Usuários

- **Roles:** Administrador (vê tudo, ignora estrutura) → Corretor → Gestor do Canal → Consultor → Assistente
- **Tabelas-chave:** `UsuarioEstruturaNegocio` (acesso: Corretora+Canal+PA, nullable="todas"), `UsuariosCanal` (hierarquia líder→subordinado), `UsuariosPontoAtendimento` (PA; consultor consulta como UsuarioId **ou** LideradoId)
- **Filtros de propostas:** mudaram AND→OR (união); Admin ignora estrutura — ver [MUDANCAS-PERMISSOES](./05-permissoes/MUDANCAS-PERMISSOES.md)

## 6. Fluxo Principal

```
Login → Dashboard → Cotação Agrícola → Proposta → Transmissão → Apólice emitida → Endosso/Sinistro
```
- `/Propostas` filtra "Proposta em negociação", "Aguardando transmissão"
- `/Apolices` filtra "Apólice emitida" (**com acento**)
- Motor de cotação: `MotorDeCotacao()` + diagnóstico `DiagnosticarPassoAPasso()` (ver SESSION-CONTEXT)

## 7. Situação Crítica (top issues)

| # | Issue | Prioridade | Ref |
|---|---|---|---|
| 1 | 4 Page controllers com view discovery quebrada (`*PageController` → Views/XPage/ inexistente) | 🔴 | [CONTROLLERS](./03-mapeamento/CONTROLLERS.md) |
| 2 | `CotacaoAgricolaPageController` duplicata | 🔴 | [CONTROLLERS](./03-mapeamento/CONTROLLERS.md) |
| 3 | 13 diretórios de views órfãs (~45 views) | 🔴 | [VIEWS-ORFAS](./03-mapeamento/VIEWS-ORFAS.md) |
| 4 | Data Protection Keys não persistem entre restarts → POSTs falham | 🚨 | [DEBITOS](./04-correcoes/DEBITOS-TECNICOS.md) |
| 5 | Swagger exposto em produção | 🟡 | [DEBITOS](./04-correcoes/DEBITOS-TECNICOS.md) |
| 6 | Google Maps `v=3.64` — prazo vencido (ago/2026) | ⚠️ | [GOOGLE-MAPS](./06-integracoes/GOOGLE-MAPS.md) |
| 7 | Views com `@model`/ViewBag potencialmente quebrados | 🚨 | [DEBITOS](./04-correcoes/DEBITOS-TECNICOS.md) |

→ **Backlog completo e ordenado:** [PLANO-CORRECOES](./04-correcoes/PLANO-CORRECOES.md)

## 8. Dados de Teste (produção)

| Entidade | ID | Detalhes |
|---|---|---|
| Proposta | `af8b2208` | Cliente `ecc8c3d9`, Aguardando transmissão |
| Propriedade | `bdd782b2` | Bebedouro/SP, 2 talhões |
| Talhão | `ca0f8ee9` | 2ha, Tipo 1, AD 1, Variedade I/A |
| Usuário | `a51c5c3d` | "Mcr Consultor", EstruturaNegocio completa |
| Produto | `f87b9586` | Sompo Agrícola Produtividade, Taxa Bebedouro SP = 18.22% |

## 9. Monitoramento Lavoura (Beta)

Etapas 1–3 ✅ (MVP + Integração Cliente/Propriedade + STAC CBERS-4A). Tabelas: `MonitoringConfigurations/Executions/Alerts`, `SatelliteScenes` (só metadados). Coleção principal: `CB4A-MUX-L4-SR-1` (NDVI B8/B7). Endpoint STAC: `https://data.inpe.br/bdc/stac/v1/`. → [MONITORAMENTO-LAVOURA](./06-integracoes/MONITORAMENTO-LAVOURA.md)

## 10. Índice Completo de Docs

Ver [README.md](./README.md) — tabela de todos os 15 arquivos por categoria.
