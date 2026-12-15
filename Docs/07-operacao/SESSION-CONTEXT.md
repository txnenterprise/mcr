# Session Context — VPS-mcr (Jun 2026)

## Projeto
- **Repository:** `E:\repos\_TXN\MCR\VPS-mcr`
- **Base:** `E:\repos\_TXN\MCR\txn-enterprise-mcr`
- **VPS:** `217.216.89.186` (root) | `mcr.cocari.txnenterprise.com.br`
- **Docker:** `docker compose -f /opt/mcr/docker-compose.yml` | Container: `mcr-api`, `mcr-postgres`, `mcr-nginx`
- **DB:** `txn_mcr` (PostgreSQL)
- **Auth:** Identity com roles (Administrador, Corretor, Gestor do Canal, Consultor, Assistente)

---

## ⚠️ Regras Críticas

### Docker Build
- **`docker compose build --no-cache` pode produzir DLL antigo** — sempre verificar com `strings /app/MCR.API.dll | grep -c 'palavraChave'` após rebuild
- Se o build falhar silenciosamente, copiar DLL manualmente:
  ```
  docker run --rm -v /opt/mcr/MCR.API:/src -v /tmp/build-output:/output mcr.microsoft.com/dotnet/sdk:7.0 bash -c 'dotnet restore /src && dotnet publish /src -c Release -o /output'
  docker cp /tmp/build-output/MCR.API.dll mcr-api:/app/MCR.API.dll
  docker restart mcr-api
  ```
- **SEMPRE copiar Views** de `Views/X/Components/*` para `Views/Shared/Components/*` após rebuild
- **SEMPRE deploy `.min.js`** além de `.js` — browser carrega `.min.js` em Produção
- `ASPNETCORE_ENVIRONMENT=Production` → browser carrega `<environment exclude="Development">`

### AmbiguousMatchException
- Controllers com `[Route("X")]` na classe — **TODAS actions devem ter `[HttpGet("Nome")]` explícito**

### EF Core
- **NÃO usar `ILike`** em queries com listas em memória — usar `.ToLower() ==`
- **NÃO usar `Include` em propriedades `[NotMapped]`** — carregar separadamente
- **FK**: `[ForeignKey(nameof(NavigationProperty))]` na FK property, NÃO na navigation
- **NÃO dois `[ForeignKey]`** — InvalidOperationException no startup

### Tipos de Parâmetros
- JS envia GUIDs como **string** na URL
- ViewComponents: usar `string propriedadeId` (não `Guid`)
- `PropostasCadastrarDTO.PropostaId` é `Guid?` (nullable)

### Razor Views
- **`@section Scripts` dentro de ViewComponent views NÃO é renderizado pelo layout**
- Referências JS devem ficar na view principal (ex: `Editar.cshtml`), não no ViewComponent
- `@model` sem prefixo `Model.` para `asp-for` (ex: `asp-for="PropostaId"` não `asp-for="Model.PropostaId"`)

---

## Rotas Principais

| Rota | Controller | Descrição |
|------|-----------|-----------|
| `/Propostas` | PropostasPageController | Grid de propostas |
| `/Propostas/Cadastrar/{id}` | PropostasPageController | Detalhe/edição proposta |
| `/Propostas/PropostasRiscos` | PropostasPageController | ViewComponent Riscos |
| `/Propostas/PropostasTalhoesRegistrar` | PropostasPageController | ViewComponent Talhoes |
| `/PropostasVistoria/VincularPropostaVistoria` | PropostasVistoriaController | POST vincular vistoria |
| `/PropostasVistoria/ListarCulturaVariedadePorGrupoId` | PropostasVistoriaController | GET variedades por grupo |
| `/PropostasStatus/SalvarStatus` | PropostasStatusController | POST salvar status |
| `/UsuarioCanal` | UsuarioCanalController | Vínculo Usuário ↔ Canal |
| `/UsuarioEstruturaNegocio` (tabela) | Via UsuarioController | Vínculo Corretora+Canal+PA |
| `/CotacaoAgricola/ProdutosDisponiveis` | CotacaoAgricolaController | GET produtos elegíveis |
| `/Cliente/AtualizarPropriedade` | ClienteController | POST atualizar propriedade |
| `/Cliente/PesquisarPropriedades` | ClienteController | GET listar propriedades |
| `/Talhao/Cadastrar` | TalhaoController | Cadastro talhão com mapa |

---

## Usuários — Vínculos Corretora/Canal/PA

### Tabela `UsuarioEstruturaNegocio`
- Define O QUE o usuário pode acessar (Corretora + Canal + PA)
- Criada durante **cadastro** e **edição** do usuário
- `UsuarioCriadorId` é obrigatório (FK para AspNetUsers)
- **Todas as 3 colunas são nullable** — vazio = "todas"

### Tabela `UsuariosCanal`
- Define hierarquia **líder → subordinado** dentro de um Canal
- Criada pela tela `/UsuarioCanal`
- **Não é** a mesma coisa que EstruturaNegocio

### Grid `/Usuario`
- Lê de `UsuarioEstruturaNegocio` (não de `UsuariosCanal`)
- Coluna "Corretora" mostra `en?.Corretora?.NomeFantasia`

### Editar Usuário (`/Usuario/Editar/{id}`)
- `UsuarioAlterarViewComponent` carrega `EstruturaNegocio` existente
- `AlterarUsuarioAsync` faz DELETE + RECREATE de `UsuarioEstruturaNegocio`
- Form usa `#enHistory` hidden field com JSON das estruturas existentes
- JS `usuario-alterar.js` gerencia a tabela de estruturas

---

## Usuários — Tabelas

| Tabela | Finalidade | FKs |
|--------|-----------|-----|
| `UsuarioEstruturaNegocio` | Acesso (Corretora+Canal+PA) | UsuarioId, CorretoraId?, CanalId?, PontoAtendimentoId? |
| `UsuariosCanal` | Hierarquia (líder→subordinado) | UsuarioId (líder), LideradoId, CanalId |
| `UsuariosPontoAtendimento` | PA do usuário | UsuarioId, PontoAtendimentoId |

---

## ViewComponents Implementados

| ViewComponent | Status |
|---|---|
| PropostasRiscos | ✅ Implementado |
| PropostasRiscosRegistrar | ✅ Implementado |
| PropostasTalhoesRegistrar | ✅ Implementado |
| PropostasVistoria | ✅ Implementado |
| PropostasVistoriaRegistrar | ✅ Implementado |
| PropostasSeguradosListar | ✅ Implementado |
| PropostasDetalhes | ✅ Implementado |
| PropostasTimeline | ✅ Implementado |
| PropostasBeneficiarios | ✅ Implementado |
| PropostasObservacoes | ✅ Implementado |
| PropostasFormaPagamentos | ✅ Implementado |
| PropostasDocumentos | ✅ Implementado |
| PropostasQuestionario | ✅ Implementado |
| PropostasOcorrencias | ✅ Implementado |
| PropostasDocumentosUpload | ✅ Implementado |
| PropostasStatus | ✅ Implementado |
| UsuarioAlterar | ✅ Implementado |
| UsuarioCadastro | ✅ Implementado |
| PropostasSeguradosRegistrar | Stub (Content("")) |
| PropostasBeneficiariosRegistrar | Stub (Content("")) |
| PropostasOcorrenciasRegistrar | Stub (Content("")) |

---

## Google Maps DrawingManager

**Status:** Descontinuado pelo Google em v3.65 (maio/2026). Fixado com `&v=3.64`.

**Janela:** até agosto/2026 quando quarterly pula para v3.65.
**Plano:** `GOOGLE-MAPS-DRAWING-MANAGER.md`
**Backup:** `Views/Talhao/Cadastrar.cshtml.bak`

---

## Tabelas de Referência (Análise de Elegibilidade)

- **Endpoint:** `GET /CotacaoAgricola/ProdutosDisponiveis`
- **Partial view:** `Views/CotacaoAgricola/Components/_ProdutosReferencia.cshtml`
- **JS:** `wwwroot/app/cotacaoAgricola/produtosReferencia.js`
- Mostra: Solo, Class.Solo, Preço Saca, Área Mín, Canal/PA ✅/❌, Área OK ✅/❌, Taxa Município, Nc65/70/75

---

## Diagnóstico Motor de Cotação

- **Endpoint:** `MotorDeCotacao()` no `CotacoesAgricolaService`
- **Passo-a-passo:** `DiagnosticarPassoAPasso()` com `ProdutosExcluidos` por etapa
- Cada passo mostra: Cultura/Safra → Canal/PA → Área → Modalidade/Preço → Solo → ClassSolo → Taxa
- Cada passo lista **quais produtos foram eliminados e por quê**

---

## Fluxo de Status (Propostas)

- `Aguardando transmissão` → `Proposta transmitida (Em análise)` → `Proposta aceita → Devolutiva da Seguradora` → `Apólice emitida`
- `/Propostas` filtra: `"Proposta em negociação"`, `"Aguardando transmissão"`
- `/Apolices` filtra: `"Apólice emitida"` (com acento!)
- `/Endosso` filtra: endossos
- `/Sinistro` filtra: sinistros
- Controller separado para cada status

---

## Dados de Teste

| Entidade | ID | Detalhes |
|----------|---|---------|
| Proposta | af8b2208 | Cliente ecc8c3d9, Status: Aguardando transmissão |
| Propriedade | bdd782b2 | Nova propriedade, Bebedouro/SP, 2 talhões |
| Talhão | ca0f8ee9 | Talhao nova proriedade, 2ha, Tipo 1, AD 1, Variedade I/A |
| Usuário | a51c5c3d | Mcr Consultor, EstruturaNegocio com Corretora+Canal+PA |
| Produto | f87b9586 | Sompo Agrícola Produtividade, Saca 60-80, Taxa Bebedouro SP=18.22% |
