# TECH_DEBT.md — Débitos Técnicos e Problemas Conhecidos

## 🚨 Críticos (precisam de correção imediata)

### 1. Data Protection Keys não persistem entre restarts
**Local:** `docker-compose.yml` + `Program.cs`
**Problema:** O volume `dataprotection_keys:/root/.aspnet/DataProtection-Keys` existe mas o container gera novas chaves a cada restart, causando:
```
CryptographicException: The key {guid} was not found in the key ring.
```
**Impacto:** Anti-forgery token inválido → POST requests falham após restart
**Solução:** Persistir keys em volume externo ou configurar proteção via Azure Key Vault / Redis

### 2. Views com @model incorreto (runtime CS1061)
**Arquivos afetados (identificados):**
- ~~`/Views/Safra/Cadastrar.cshtml`~~ ✅ corrigido
- ~~`/Views/Propriedade/Cadastrar.cshtml`~~ ✅ corrigido
- ~~`/Views/Seguradora/Cadastrar.cshtml`~~ ✅ corrigido
- `/Views/Cultura/Index.cshtml` — ❌ usa `IList<CulturaEntity>`? (verificar se view já foi corrigida)
- Outras views podem ter o mesmo problema

**Causa raiz:** As views foram copiadas do projeto antigo que usava ViewModels wrapper (`Model.Propriedade.Sucesso`), mas o `@model` foi alterado para Entity (`PropriedadeEntity`) que não tem `.Propriedade`

**Impacto:** Runtime `CompilationFailedException` em qualquer acesso à rota

### 3. DashboardModels.cs com namespace do projeto antigo
**Status:** ✅ Corrigido (era `TXNEnterprise.InsuranceQuote.Portal.Models.Dashboard` → `MCR.API.Models.Dashboard`)

### 4. EstruturaRiscoModel duplicado em 2 namespaces
**Status:** ✅ Corrigido (unificado em `MCR.API.Models.ViewModels`)

---

## 🔴 Altos

### 5. Encoding corrompido em 65 arquivos .cshtml
**Status:** ✅ Corrigido (Windows-1252 → UTF-8)
**Sintoma:** Caracteres como `ó`, `ú`, `ç` apareciam como `?` no navegador

### 6. Page Controllers sem injeção de serviços (stubs)
**Status:** ✅ Corrigido (injetados: IClienteService, ITalhaoService, IBeneficiarioService, ICanalService, ICorretoraService, ICulturaService, IPontoAtendimentoService, IPropriedadeService, ISafraService, ISeguradoraService, ISubvencaoFederalService, ISubvencaoEstadualService, IProdutosService, IPropostasService, ICotacoesAgricolaService, IUsuarioService)
**Antes:** Todos retornavam `View()` sem model → NullReferenceException
**Depois:** Cada controller injeta seu service e retorna View(model populado)

### 7. ClienteModel incompleto
**Status:** ✅ Corrigido (adicionados: `ObjectImagemCPF`, `ObjectImagemRG`, `JsonVinculosFamiliar`, `selectedItems`, `PropriedadeModel`)
**Problema:** A view `Cliente/Cadastrar.cshtml` acessava essas propriedades mas `ClienteModel` não as tinha → CS1061

### 8. TalhaoModel incompleto
**Status:** ✅ Corrigido (adicionados: `ImageJson`, `KmlJson`, `ImagensJson`, `KmlsJson`, `ListaKmlFiles`, `ItensPorPagina`, `PesquisaPropriedadeId`)

---

## 🟡 Médios

### 9. Modelos duplicados entre namespaces
**Problema:** `DashboardDataResponse` e `SubtotalData` estão definidos em:
- `MCR.API.Models.Dashboard` (DashboardModels.cs)
- `MCR.API.Services.Interfaces` (IDashboardService.cs)
**Risco:** Se alguém importar ambos namespaces no mesmo arquivo, compilação quebra
**Solução:** Remover do service interface e importar do models namespace

### 10. BaseController não implementa logo do parceiro
**Projeto antigo:** `BaseController.OnActionExecuting()` carregava logo + cor + nome do parceiro em ViewData
**Projeto novo:** `BaseController` vazio (sem `IParametrizacaoMultiCalculoParceiroService`)
**Impacto:** `ViewData["LogoParceiro"]` nunca é setado → layout pode não renderizar logo
**Solução:** Implementar `BaseController` completo ou remover dependências do layout

### 11. Views com ViewBag não populado
**Arquivos afetados:**
- `Views/Cliente/Cadastrar.cshtml` — usa `ViewBag.FaixasRenda` e `ViewBag.Bancos` (não populados)
- ~~`Views/Talhao/Cadastrar.cshtml`~~ ✅ corrigido (ViewBag.Propriedades, GoogleMapsApiKey)
- `Views/EstruturaNegocio/Index.cshtml` — usa `CanalModel` com propriedades que não existem (PesquisaRazaoSocial, PesquisaAtivoInativo, PesquisaRazaoSocialPA, PesquisaAtivoInativoPA)
- `Views/PontoAtendimento/Index.cshtml` — usa `PontoAtendimentoModel` com propriedades que não existem (PesquisaRazaoSocial, PesquisaCanalRazaoSocial)
- `Views/Canal/Index.cshtml` — usa `CanalModel` com PesquisaRazaoSocial (não existia — adicionado)
**Solução:** Adicionar propriedades aos ViewModels ou popular ViewBag nos controllers

### 12. Swagger exposto em produção
**Local:** `Program.cs` linha 174-175
**Problema:** Swagger UI disponível em `/swagger` sem restrição de acesso
**Risco:** Exposição de endpoints da API
**Solução:** Adicionar `app.Environment.IsDevelopment()` check

---

## 🟢 Baixos

### 13. Uso de `[HttpPost]` sem antiforgery token em alguns endpoints
**Local:** Múltiplos controllers
**Risco:** CSRF
**Solução:** Adicionar `[ValidateAntiForgeryToken]` nos POSTs que não são API

### 14. Sem tratamento de erro 404 customizado
**Local:** Nenhum middleware ou página 404
**Comportamento:** Página ASP.NET Core default
**Solução:** Adicionar `UseStatusCodePagesWithReExecute`

### 15. Nenhum teste automatizado
**Problema:** Projeto não possui testes unitários, de integração ou e2e
**Risco:** Regressões silenciosas
**Solução:** Iniciar com testes nos controllers e serviços mais críticos

### 16. Sem cache (Redis / MemoryCache)
**Impacto:** Consultas repetitivas ao banco (ex: dropdowns de safra/cultura no dashboard)
**Solução:** Adicionar `IMemoryCache` ou Redis para dados de lookup

### 17. Sem logging estruturado
**Projeto antigo:** Serilog com Elasticsearch + CloudWatch
**Projeto novo:** Apenas `Console.WriteLine()` em Program.cs
**Solução:** Adicionar Serilog ou OpenTelemetry

### 18. Migrations automáticas no startup
**Problema:** `db.Database.Migrate()` roda em todo startup — pode causar locks no banco
**Solução:** Separar migração para comando manual ou job específico

### 19. Connection string hardcoded via env vars
**Problema:** `appsettings.Production.json` não versionado — senhas em environment variables
**Risco:** Vazamento de credenciais em logs de CI/CD
**Solução:** Usar Secret Manager ou HashiCorp Vault

### 20. Views sem responsividade testada
**Problema:** Views foram copiadas do projeto antigo — podem não estar otimizadas para mobile
**Solução:** Testar em viewports menores

---

## 📋 Checklist de Correções Realizadas

### Controllers
- [x] `ClienteController` — injeta `IClienteService`, `Index()` paginado
- [x] `TalhaoController` — injeta `ITalhaoService` + `IPropriedadeService`, popula ViewBag
- [x] `BeneficiarioController` — injeta `IBeneficiarioService`
- [x] `CanalController` — injeta `ICanalService`
- [x] `CorretoraController` — injeta `ICorretoraService`
- [x] `CulturaController` — injeta `ICulturaService`
- [x] `PontoAtendimentoController` — injeta `IPontoAtendimentoService`
- [x] `PropriedadeController` — injeta `IPropriedadeService`
- [x] `SafraController` — injeta `ISafraService`
- [x] `SeguradoraController` — injeta `ISeguradoraService`
- [x] `SubvencaoFederalController` — injeta `ISubvencaoFederalService`
- [x] `SubvencaoEstadualController` — injeta `ISubvencaoEstadualService`
- [x] `ProdutosPageController` — injeta `IProdutosService`
- [x] `PropostasPageController` — injeta `IPropostasService`, retorna DTO correto
- [x] `ApolicesPageController` — injeta `IPropostasService`, retorna DTO correto
- [x] `EndossoController` — injeta `IPropostasService`, retorna DTO correto
- [x] `SinistroController` — injeta `IPropostasService`, retorna DTO correto
- [x] `CotacaoAgricolaPageController` — injeta `ICotacoesAgricolaService` + `ISafraService` + `ICulturaService`
- [x] `EstruturaRiscoController` — injeta `IPropostasService`, mapeia `EstruturaRiscoItem`
- [x] `UsuarioPageController` — injeta `IUsuarioService`

### Modelos
- [x] `ClienteModel` — adicionados `ObjectImagemCPF`, `ObjectImagemRG`, `JsonVinculosFamiliar`, `selectedItems`, `PropriedadeModel`
- [x] `TalhaoModel` — adicionados `ImageJson`, `KmlJson`, `ImagensJson`, `KmlsJson`, `ListaKmlFiles`, `ItensPorPagina`, `PesquisaPropriedadeId`
- [x] `SafraModel` — criado (wrapper para SafraEntity)
- [x] `SeguradoraModel` — criado (wrapper para SeguradoraEntity)
- [x] `CanalModel` — adicionados `PesquisaRazaoSocial`, `PesquisaAtivoInativo`, `PesquisaRazaoSocialPA`, `PesquisaAtivoInativoPA`
- [x] `PontoAtendimentoModel` — adicionados `PesquisaRazaoSocial`, `PesquisaCanalRazaoSocial`
- [x] `EstruturaRiscoModel` — movido para `MCR.API.Models.ViewModels`
- [x] `DashboardModels.cs` — namespace corrigido

### Views
- [x] `Safra/Cadastrar.cshtml` — `@model` corrigido de `SafraEntity` para `SafraModel`
- [x] `Propriedade/Cadastrar.cshtml` — `@model` corrigido de `PropriedadeEntity` para `PropriedadeModel`
- [x] `Seguradora/Cadastrar.cshtml` — `@model` corrigido de `SeguradoraEntity` para `SeguradoraModel`
- [x] `Cultura/Index.cshtml` — `@model` corrigido para `IList<CulturaEntity>`
- [x] `Safra/Index.cshtml` — `@model` corrigido para `IList<SafraEntity>`
- [x] `Seguradora/Index.cshtml` — `@model` corrigido para `IList<SeguradoraEntity>`
- [x] `Propriedade/Index.cshtml` — `@model` corrigido para `IList<PropriedadeEntity>` + ViewBag
- [x] `CotacaoAgricola/Index.cshtml` — `@model` corrigido para `IList<CotacoesAgricolaEntity>` + ViewBag
- [x] 65 views com encoding corrigido

### Infraestrutura
- [x] Docker build com `--no-cache` sempre que modelos ou views mudarem
