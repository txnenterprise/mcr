# CONTEXT.md — Resumo Único de Contexto do Projeto MCR

> **Consolidado em:** 08/10/2026 · **Atualizado:** 08/12/2026 (migração Hostinger)
> **Fontes:** documentos de contexto de `E:\repos\_TXN\MCR\VPS-mcr` (12 .md + .txt), `txn-enterprise-mcr\GUIA_CRIACAO_USUARIOS.md` e declarações do usuário.
> **Migração:** ver `Docs/07-operacao/MIGRACAO-HOSTINGER-2026-12.md` · **Handoff:** `E:\repos\_TXN\MCR\HANDOFF-2026-12-08.md`

---

## 1. Mapa de Repositórios

| Diretório | Papel | Origem da informação |
|---|---|---|
| `E:\repos\_TXN\MCR\mcr` | **Repo git atual** → `github.com/txnenterprise/mcr` (código + CI + Docs) | Usuário |
| `E:\repos\_TXN\MCR\.acessos` | **Credenciais VPS — FORA de git** (nunca commitar) | Sessão 08/12/2026 |
| `E:\repos\_TXN\MCR\VPS-cocamar` | Config local VPS cocamar (Hostinger) — sem git | Sessão 08/12/2026 |
| `E:\repos\_TXN\MCR\VPS-mcr` | Docs legados + working copy VPS cocari (antiga, morta) | Usuário + docs internos |
| `E:\repos\_TXN\MCR\txn-enterprise-mcr` | **Base legada** TXNEnterprise (sob demanda) | Usuário + SESSION-CONTEXT |
| `E:\repos\_TXN\MCR\HANDOFF-2026-12-08.md` | Pendências pós-migração (secrets/commit amanhã) | Sessão 08/12/2026 |

**Regra de estrutura:** código → GitHub genérico `mcr`; cada VPS tem pasta local `VPS-*` até existirem camadas de deploy por VPS no Actions.

---

## 2. Deploy / Infraestrutura (ATUAL 08/12/2026)

- **VPS ativa:** Hostinger (IP em `.acessos/VPS_hostinger.txt` — fora do git) | Domínio: `mcr.cocamar.txnenterprise.com.br`
- **Escopo:** cocamar = homolog/PRD único · job `deploy-cocari` **desativado** (`if: false`) · `mcr-homologacao` fora de escopo
- **Deploy dir:** `/opt/mcr-cocamar` · imagem `ghcr.io/txnenterprise/mcr/mcr-api:latest`
- **Stack:** nginx-proxy (80/443) + acme-companion + mcr-api (.NET 7) + PostgreSQL 15 (`txn_mcr`)
- **Backup:** cron `/opt/backup-mcr.sh` 03:15, retenção 30 dias
- **Pipeline de request:** Browser → Nginx (HTTPS) → mcr-api:80 → ForwardedHeaders → ExceptionMiddleware → StaticFiles → CORS → Swagger → Auth (Identity/JWT) → API routes + MVC `{controller=Login}/{action=Index}/{id?}`

### Regras críticas de deploy (SESSION-CONTEXT)

1. **`docker compose build --no-cache` pode produzir DLL antiga** — sempre verificar: `strings /app/MCR.API.dll | grep -c 'palavraChave'` após rebuild
2. Se build falhar silenciosamente → copiar DLL manualmente via container SDK (`dotnet publish` + `docker cp` + `docker restart mcr-api`)
3. **SEMPRE copiar Views** de `Views/X/Components/*` para `Views/Shared/Components/*` após rebuild
4. **SEMPRE deploy `.min.js` além de `.js`** — em `ASPNETCORE_ENVIRONMENT=Production` o browser carrega a versão `.min.js` (tag `<environment exclude="Development">`)

---

## 3. Arquitetura (resumo)

- **Backend:** .NET 7 (C#), ASP.NET Core MVC + WebAPI
- **ORM:** EF Core 7 + Npgsql (PostgreSQL 15), `QueryTrackingBehavior.NoTracking` por padrão
- **Auth:** ASP.NET Core Identity + JWT Bearer — Policy Scheme `IdentityOrJwt` (Cookie para páginas MVC, Bearer para API; seleciona pelo header `Authorization`)
- **Frontend:** Razor Views, jQuery, Bootstrap 5, Select2, SweetAlert2, DataTables
- **Único DbContext:** `DbContextMCR` (`Repository/`), herda `IdentityDbContext<UsuarioEntity, IdentityRole<Guid>, Guid>`
- **Padrão:** Page Controllers (MVC, retornam Views) + API Controllers (JSON, prefixo `api/` plural kebab-case) + Services (interface em `Services/Interfaces/`, impl em `Services/Implementations/`, DI `Scoped` no Program.cs, ~30 registros)
- **Entities:** `XxxEntity` com `Id (Guid)` + `[NotMapped] Sucesso/Mensagem/TotalItems/TotalPages`
- **Migrations:** automáticas no startup (`db.Database.Migrate()`)
- **Sem:** cache, background jobs, testes automatizados, logging estruturado (só `Console.WriteLine`)
- **Escopo de módulos:** Auth/Usuários, Dashboard, Cadastros Base (Cliente/Propriedade/Talhão/Beneficiário), Cotações Agrícolas, Propostas/Apólices, Endossos, Sinistros, Produtos+Taxas, Taxonomia (Safra/Cultura/Seguradora/Subvenções), Estrutura (Canal/PA/Corretora), Usuários & Permissões

### Contagem de controllers (CONTROLLER_MAPPING)
- Page Controllers 🟢 OK: **22** | 🟡 MISMATCH: **4** | 🔵 Duplicata: **1**
- API Controllers (incl. sub-controllers): **36** → **Total 63**

### Fluxo principal
```
Login → Dashboard → Cotação Agrícola (Cadastrar)
  → Proposta (Gerar) → Transmissão → Seguradora → Apólice Emitida → Endosso/Sinistro
```

---

## 4. Regras Críticas de Código (SESSION-CONTEXT)

- **AmbiguousMatchException:** controllers com `[Route("X")]` na classe → TODAS actions precisam de `[HttpGet("Nome")]` explícito
- **EF Core:** NÃO usar `ILike` com listas em memória (usar `.ToLower() ==`); NÃO `Include` em propriedade `[NotMapped]`; FK: `[ForeignKey(nameof(Nav))]` na propriedade FK, NUNCA na navigation; NUNCA dois `[ForeignKey]` na mesma propriedade (InvalidOperationException no startup)
- **Parâmetros:** JS envia GUIDs como string na URL → ViewComponents usam `string propriedadeId` (não `Guid`); `PropostasCadastrarDTO.PropostaId` é `Guid?`
- **Razor:** `@section Scripts` dentro de view de ViewComponent NÃO renderiza no layout (referenciar JS na view principal); `asp-for` sem prefixo `Model.` (ex: `asp-for="PropostaId"`)

---

## 5. Modelo de Permissões e Usuários

### Roles (Identity) e hierarquia
```
Administrador (vê TODAS as propostas, ignora estrutura)
  └── Corretor → Gestor do Canal → Consultor → Assistente (não gerencia ninguém)
```
Hierarquia de criação: Admin cria todos; Corretor cria Gestor/Consultor/Assistente; Gestor do Canal cria Consultor/Assistente; Consultor cria Assistente.

### Tabelas-chave
| Tabela | Finalidade | FKs / detalhes |
|---|---|---|
| `UsuarioEstruturaNegocio` | **Acesso** (Corretora+Canal+PA) | UsuarioId, CorretoraId?, CanalId?, PontoAtendimentoId? — todas nullable (vazio = "todas"); UsuarioCriadorId obrigatório; criada no cadastro E edição |
| `UsuariosCanal` | **Hierarquia** líder→subordinado | UsuarioId (líder), LideradoId, CanalId — tela `/UsuarioCanal` |
| `UsuariosPontoAtendimento` | PA do usuário | UsuarioId, PontoAtendimentoId, LideradoId, CanalId |

- Grid `/Usuario` lê de `UsuarioEstruturaNegocio` (NÃO de `UsuariosCanal`)
- Editar usuário: `UsuarioAlterarViewComponent` + `AlterarUsuarioAsync` faz **DELETE + RECREATE** de EstruturaNegocio; form usa `#enHistory` (JSON das estruturas); JS `usuario-alterar.js`

### Mudança crítica de lógica de filtros (RESUMO_VISUAL_MUDANCAS)
- **ANTES:** filtros AND (CorretoraId E CanalId E PA) — proposta com PA NULL não aparecia
- **DEPOIS:** filtros **OR** — união dos matches ✅
- **DEPOIS:** Consultor também consulta `UsuariosPontoAtendimento` (como UsuarioId **ou** LideradoId) e faz união com EstruturaNegocio
- **DEPOIS:** Admin ignora estrutura e vê tudo
- ⚠️ Pontos de atenção: tabela `UsuariosPontoAtendimento` é chave para consultores (sem dados = consultor não vê propostas); lógica OR pode retornar mais propostas que o esperado
- Análise registrada após remoção dos commits `fe9bb58`, `31b4135`, `577ed94`

### Fluxo de status de propostas
```
Aguardando transmissão → Proposta transmitida (Em análise) → Proposta aceita → Devolutiva da Seguradora → Apólice emitida
```
- `/Propostas` filtra: `"Proposta em negociação"`, `"Aguardando transmissão"`
- `/Apolices` filtra: `"Apólice emitida"` (**com acento!**) | `/Endosso` filtra endossos | `/Sinistro` filtra sinistros — controller separado por status

### Guia de criação de usuários (txn-enterprise-mcr)
- UI: `/Usuario/Cadastrar`; senha ≥8 com maiúscula/minúscula/número/especial
- Corretor/Gestor/Consultor/Assistente exigem Corretora+Canal+PA vinculados
- Tabelas: AspNetUsers/Roles/UserRoles + UsuarioCorretora + UsuarioCanal + UsuarioPontoAtendimento
- Autenticação: Identity (local) ou Microsoft OAuth
- Arquivos legado: `UsuarioController.cs`, `UsuarioCadastroViewComponent.cs`, `UserFactory.cs`, `UsuarioService.cs`

---

## 6. Fluxos e Rotas Principais

| Rota | Controller | Descrição |
|------|-----------|-----------|
| `/Propostas` | PropostasPageController | Grid de propostas |
| `/Propostas/Cadastrar/{id}` | PropostasPageController | Detalhe/edição |
| `/Propostas/PropostasRiscos` / `PropostasTalhoesRegistrar` | PropostasPageController | ViewComponents |
| `/PropostasVistoria/VincularPropostaVistoria` | PropostasVistoriaController | POST vincular vistoria |
| `/PropostasStatus/SalvarStatus` | PropostasStatusController | POST salvar status |
| `/UsuarioCanal` | UsuarioCanalController | Vínculo Usuário ↔ Canal |
| `/UsuarioEstruturaNegocio` (tabela) | Via UsuarioController | Corretora+Canal+PA |
| `/CotacaoAgricola/ProdutosDisponiveis` | CotacaoAgricolaController | GET produtos elegíveis |
| `/Cliente/AtualizarPropriedade`, `/Cliente/PesquisarPropriedades` | ClienteController | Propriedades |
| `/Talhao/Cadastrar` | TalhaoController | Cadastro talhão com mapa |

**Detalhamento completo de fluxos:** ver `VPS-mcr\FLOW_MAPPING.md` (login, dashboard, cotação, propostas, CRUD genérico, cliente, talhão, apólices/endossos/sinistros, usuários, estruturas, documentos, produtos/taxas, status, ocorrências + tabela View→Controller→Service).

**ViewComponents:** 16 implementados (PropostasRiscos, RiscosRegistrar, TalhoesRegistrar, Vistoria, VistoriaRegistrar, SeguradosListar, Detalhes, Timeline, Beneficiarios, Observacoes, FormaPagamentos, Documentos, Questionario, Ocorrencias, DocumentosUpload, Status, UsuarioAlterar, UsuarioCadastro) + 3 stubs `Content("")` (SeguradosRegistrar, BeneficiariosRegistrar, OcorrenciasRegistrar).

**Motor de cotação:** `MotorDeCotacao()` em `CotacoesAgricolaService` + diagnóstico `DiagnosticarPassoAPasso()` (Cultura/Safra → Canal/PA → Área → Modalidade/Preço → Solo → ClassSolo → Taxa), lista produtos eliminados por etapa. Endpoint `GET /CotacaoAgricola/ProdutosDisponiveis` + partial `_ProdutosReferencia.cshtml` + JS `produtosReferencia.js` (mostra Solo, Preço Saca, Área Mín, ✅/❌, Taxa Município, Nc65/70/75).

---

## 7. Situação dos Controllers/Views (CONTROLLER_MAPPING + ORPHAN_VIEWS)

### 🟡 View Discovery MISMATCH (4 — correção simples)
| Controller | Busca em | Views estão em |
|---|---|---|
| `ProdutosPageController` | `Views/ProdutosPage/` ❌ | `Views/Produtos/` |
| `PropostasPageController` | `Views/PropostasPage/` ❌ | `Views/Propostas/` |
| `ApolicesPageController` | `Views/ApolicesPage/` ❌ | `Views/Apolices/` |
| `UsuarioPageController` | `Views/UsuarioPage/` ❌ | `Views/Usuario/` |

Correção: caminho explícito `return View("~/Views/X/Index.cshtml", model)` OU renomear controller.

### 🔵 Duplicata
`CotacaoAgricolaPageController` (remover — `CotacaoAgricolaController` já serve as views).

### 🔴 Views órfãs (13 diretórios, ~45 .cshtml)
| Grupo | Views | Origem legado | Prioridade |
|---|---|---|---|
| `Cotacao/` | 7 | CotacaoController.cs (2875 linhas, BaseController) | 🔴 Crítico (multi-cálculo) |
| `Usuario/` | 6+2 components | — (só mismatch) | 🔴 Crítico (correção baixa) |
| `Configuration/` | 2 | ConfigurationController.cs (78 linhas) — services `IInfraServices` prontos | 🟡 |
| `LoginSeguradora/` | 1 | LoginSeguradoraController.cs | 🟢 nicho |
| `Parametrizacao*` (5 dirs) | 14 | ~400 linhas, sem services | 🟢 baixa |
| `UsuarioCanal/` | 3 | UsuarioCanalController.cs (117 linhas) | 🟡 hierarquia |
| `UsuarioPontoAtendimento/` | 3 | UsuarioPontoAtendimentoController.cs (125 linhas) | 🟡 hierarquia |
| `Relatorio/`, `TestePermissoes/` | 2 | placeholders/debug | 🟢 |

**Ação imediata recomendada (MISSING_FLOWS):** 1) corrigir view discovery dos 4 Page controllers + remover duplicata; 2) recriar `UsuarioController`/`UsuarioCanal`/`UsuarioPontoAtendimento`; 3) recriar `ConfigurationController`.

---

## 8. Débitos Técnicos (TECH_DEBT)

### 🚨 Críticos
1. **Data Protection Keys não persistem entre restarts** → `CryptographicException` key ring → POSTs falham após restart (volume existe mas chaves regeneram)
2. **Views com `@model` incorreto** → CS1061/CompilationFailedException em runtime (Safra/Propriedade/Seguradora/Cultura/Index corrigidos; outras podem ter o mesmo problema)

### 🔴 Altos (já corrigidos ✅)
DashboardModels namespace, EstruturaRiscoModel duplicado, encoding 65 views Windows-1252→UTF-8, Page controllers sem DI (stubs), ClienteModel/TalhaoModel incompletos.

### 🟡 Médios (abertos)
9. `DashboardDataResponse`/`SubtotalData` duplicados em 2 namespaces
10. `BaseController` vazio — `ViewData["LogoParceiro"]` nunca setado
11. Views com ViewBag não populado: `Cliente/Cadastrar` (FaixasRenda, Bancos), `EstruturaNegocio/Index`, `PontoAtendimento/Index`, `Canal/Index`
12. **Swagger exposto em produção** (`/swagger` sem restrição)

### 🟢 Baixos (abertos)
13. `[HttpPost]` sem antiforgery em alguns endpoints (CSRF) | 14. sem 404 customizado | 15. **zero testes automatizados** | 16. sem cache | 17. sem logging estruturado (legado usava Serilog) | 18. `Migrate()` em todo startup (locks) | 19. connection string via env vars | 20. responsividade não testada

---

## 9. Google Maps DrawingManager (pendência com prazo)

- **DrawingManager descontinuado** (removido em v3.65, mai/2026) — fixado `&v=3.64` em 5 views: `Talhao/Cadastrar`, `Talhao/Gerenciar`, `Propriedade/Gerenciar`, `Cliente/Gerenciar`, `Cliente/Cadastrar`
- **Janela declarada:** até ago/2026 → ⚠️ **prazo já passou (out/2026)** — verificar se `v=3.64` ainda serve; se não, Opção B recomendada: wrapper custom de polygon drawing (~30 linhas, mousedown/click + `google.maps.Polygon editable`)
- Opção A: baixar JS local v3.64 (risco ToS) | Opção C: Leaflet **rejeitada** pelo usuário ("nem de longe fica perto do Google")
- API Key: `AIzaSyBjUtP8FEbSpKjbU4JY6p9LU-vURNN7e48` (`appsettings.json` → `GoogleMaps:ApiKey`)
- Backup: `Views/Talhao/Cadastrar.cshtml.bak` (v3.55)

---

## 10. Monitoramento da Lavoura (Beta) — docs/

**Status:** Etapa 1 (MVP) ✅ | Etapa 2 (Integração Cliente/Propriedade) ✅ | Etapa 3 (STAC CBERS-4A) ✅ | Etapa 4 (futuro)

- **Tabelas:** `MonitoringConfigurations`, `MonitoringExecutions`, `MonitoringAlerts`, `SatelliteScenes` (só metadados, nunca imagens)
- **Componentes:** `IMonitoramentoService`, `MonitoramentoController`, partial `Views/Propriedade/_Monitoramento.cshtml` (aba "Monitoramento (Beta)" em `Gerenciar`)
- **Satélite:** `ISatelliteProvider` → `CbersStacProvider` (STAC INPE) + `KmlHelper` (KML→bbox, sem PostGIS)
- **Coleção principal:** `CB4A-MUX-L4-SR-1` (MUX 16m, Surface Reflectance, COG; NDVI = (B8−B7)/(B8+B7); CMASK nuvens; ~32–51 MB/banda; URL pública sem auth)
- **Complementar:** `CB4A-WPM-L4-DN-1` (8m) para <20 ha | WFI 55m só regional | WPM-PCA-Fused (2m RGB) **sem NIR — não serve para NDVI**
- **Endpoint STAC:** `https://data.inpe.br/bdc/stac/v1/` (validado 28/07/2026, HTTP 200) — NÃO usar endpoints legados `dpi.inpe.br`
- **Etapa 4 futuro:** download temporário → recorte → NDVI (B7 Red + B8 NIR) → worker background
- **Riscos:** `Gerenciar.cshtml` já tem 731 linhas com JS complexo → usar partial dedicada; zero testes

---

## 11. Dados de Teste (SESSION-CONTEXT)

| Entidade | ID | Detalhes |
|----------|---|---------|
| Proposta | `af8b2208` | Cliente `ecc8c3d9`, Status: Aguardando transmissão |
| Propriedade | `bdd782b2` | Bebedouro/SP, 2 talhões |
| Talhão | `ca0f8ee9` | "Talhao nova proriedade", 2ha, Tipo 1, AD 1, Variedade I/A |
| Usuário | `a51c5c3d` | "Mcr Consultor", EstruturaNegocio com Corretora+Canal+PA |
| Produto | `f87b9586` | Sompo Agrícola Produtividade, Saca 60-80, Taxa Bebedouro SP = 18.22% |

---

## 12. Pontos Frágeis / Débitos Herdados do Projeto Antigo (PROJECT_CONTEXT)

1. Data Protection Keys (ver §8) | 2. `@model` incorreto em views | 3. Modelos duplicados | 4. BaseController sem ViewData de logo | 5. Sem cache | 6. Sem background jobs (transmissão/PDF síncronos) | 7. Antiforgery quebra após restart

**Débitos de migração:** views herdadas com namespace incorreto; `ClienteModel` com propriedades extras; encoding corrompido (corrigido); controllers CRUD inicialmente stub (corrigidos com DI).

**Acoplamentos fortes:** Propostas ↔ integração seguradora (transmissão externa NÃO implementada neste projeto); Cotação → Proposta (`GerarPropostaAsync`); Dashboard agrega Propostas+Corretora+Canal+Cultura+Safra; Views ↔ ViewModels tipados (mudança quebra em runtime).

---

## 13. Índice das Fontes

| Documento | Caminho | Conteúdo |
|---|---|---|
| SESSION-CONTEXT.md | `VPS-mcr\` | Estado sessão Jun/2026, regras críticas, rotas, dados de teste |
| PROJECT_CONTEXT.md | `VPS-mcr\` | Visão geral, stack, controllers, services, regras, DB |
| ARCHITECTURE_MAP.md | `VPS-mcr\` | Infra Docker, pipeline, auth dual, camadas, DI, namespaces |
| FLOW_MAPPING.md | `VPS-mcr\` | 16 fluxos detalhados + tabela View→Controller→Service |
| CONTROLLER_MAPPING.md | `VPS-mcr\` | 63 controllers, status view discovery |
| ORPHAN_VIEWS.md | `VPS-mcr\` | Views órfãs por categoria |
| MISSING_FLOWS.md | `VPS-mcr\` | 9 fluxos perdidos na refatoração + ação imediata |
| TECH_DEBT.md | `VPS-mcr\` | 20 débitos + checklist de correções |
| GOOGLE-MAPS-DRAWING-MANAGER.md | `VPS-mcr\` | Plano DrawingManager |
| RESUMO_VISUAL_MUDANCAS.txt | `VPS-mcr\` | Mudança AND→OR de permissões, cenários de teste |
| AGENTS.md | `VPS-mcr\` | Credenciais de deploy VPS |
| docs/monitoramento-lavoura.md | `VPS-mcr\` | Módulo monitoramento (Etapas 1–3) |
| docs/analise-colecoes-cbers4a.md | `VPS-mcr\` | Análise STAC CBERS-4A |
| GUIA_CRIACAO_USUARIOS.md | `txn-enterprise-mcr\` | Criação de usuários/roles |

---

## 14. Atenção Imediata (ao retomar trabalho)

1. **⚠️ Google Maps `v=3.64`** — prazo declarado ago/2026 já passou; validar se o pin ainda funciona
2. **⚠️ Docs com 3–4 meses** — estado real do código pode divergir (Ordem de Autoridade: código/behavior > docs)
3. **Pendências de baixo esforço:** view discovery dos 4 Page controllers + remoção de `CotacaoAgricolaPageController`
4. **Mnemonic não está configurado** neste ambiente (§16 do AGENTS.md global sem implementação ativa) — contexto persiste apenas em arquivos como este
