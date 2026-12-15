# CONTROLLER_MAPPING.md — Mapeamento Controller → View

## Mapeamento Completo

### Page Controllers com View Discovery Funcional (22 controllers)

| Controller | View Directory | Rota | Status |
|-----------|---------------|------|--------|
| `ClienteController` | `Views/Cliente/` | `/Cliente` | 🟢 OK |
| `PropriedadeController` | `Views/Propriedade/` | `/Propriedade` | 🟢 OK |
| `TalhaoController` | `Views/Talhao/` | `/Talhao` | 🟢 OK |
| `BeneficiarioController` | `Views/Beneficiario/` | `/Beneficiario` | 🟢 OK |
| `CanalController` | `Views/Canal/` | `/Canal` | 🟢 OK |
| `PontoAtendimentoController` | `Views/PontoAtendimento/` | `/PontoAtendimento` | 🟢 OK |
| `CorretoraController` | `Views/Corretora/` | `/Corretora` | 🟢 OK |
| `CulturaController` | `Views/Cultura/` | `/Cultura` | 🟢 OK |
| `SafraController` | `Views/Safra/` | `/Safra` | 🟢 OK |
| `SeguradoraController` | `Views/Seguradora/` | `/Seguradora` | 🟢 OK |
| `SubvencaoFederalController` | `Views/SubvencaoFederal/` | `/SubvencaoFederal` | 🟢 OK |
| `SubvencaoEstadualController` | `Views/SubvencaoEstadual/` | `/SubvencaoEstadual` | 🟢 OK |
| `EndossoController` | `Views/Endosso/` | `/Endosso` | 🟢 OK |
| `SinistroController` | `Views/Sinistro/` | `/Sinistro` | 🟢 OK |
| `EstruturaNegocioController` | `Views/EstruturaNegocio/` | `/EstruturaNegocio` | 🟢 OK |
| `EstruturaRiscoController` | `Views/EstruturaRisco/` | `/EstruturaRisco` | 🟢 OK |
| `HomeController` | `Views/Home/` | `/Home` | 🟢 OK |
| `LoginController` | `Views/Login/` | `/Login` | 🟢 OK |
| `DashboardController` | `Views/Dashboard/` | `/Dashboard` | 🟢 OK |
| `SqlQueryController` | `Views/SqlQuery/` | `/SqlQuery` | 🟢 OK |
| `FileController` | `Views/File/` | `/File` | 🟢 OK |
| `CotacaoAgricolaController` | `Views/CotacaoAgricola/` | `/CotacaoAgricola` | 🟢 OK |

### Page Controllers com View Discovery QUEBRADA (4 controllers)

| Controller | Busca em | Views estão em | Ação Necessária |
|-----------|---------|---------------|----------------|
| `ProdutosPageController` | `Views/ProdutosPage/` ❌ | `Views/Produtos/` | Mudar `return View()` para `return View("~/Views/Produtos/Index.cshtml", model)` |
| `PropostasPageController` | `Views/PropostasPage/` ❌ | `Views/Propostas/` | Mudar `return View()` para `return View("~/Views/Propostas/Index.cshtml", model)` |
| `ApolicesPageController` | `Views/ApolicesPage/` ❌ | `Views/Apolices/` | Mudar `return View()` para `return View("~/Views/Apolices/Index.cshtml", model)` |
| `UsuarioPageController` | `Views/UsuarioPage/` ❌ | `Views/Usuario/` | Mudar `return View()` para `return View("~/Views/Usuario/Index.cshtml", model)` OU renomear controller |

### Controllers Duplicados (1 par)

| Controller | Views | Ação |
|-----------|-------|------|
| `CotacaoAgricolaController` ✅ | `Views/CotacaoAgricola/` | Manter — é o controller correto |
| `CotacaoAgricolaPageController` ❌ | (mesma) | Remover — duplicata sem função |

---

## API Controllers (não retornam Views)

| Controller | Rota API | Função |
|-----------|---------|--------|
| `AuthController` | `api/auth` | Login JWT |
| `DashboardApiController` | `api/dashboard` | Dados dashboard |
| `PropostasController` | `api/propostas` | CRUD + sub-recursos |
| `ClientesController` | `api/clientes` | CRUD clientes |
| `PropriedadesController` | `api/propriedades` | CRUD propriedades |
| `TalhoesController` | `api/talhoes` | CRUD talhões |
| `SeguradorasController` | `api/seguradoras` | CRUD seguradoras |
| `SafrasController` | `api/safras` | CRUD safras |
| `CulturasController` | `api/culturas` | CRUD culturas |
| `CanaisController` | `api/canais` | CRUD canais |
| `PontosAtendimentoController` | `api/pontos-atendimento` | CRUD PA |
| `CorretorasController` | `api/corretoras` | CRUD corretoras |
| `BeneficiariosController` | `api/beneficiarios` | CRUD beneficiários |
| `SubvencoesFederaisController` | `api/subvencoes-federais` | CRUD subvenções federais |
| `SubvencoesEstaduaisController` | `api/subvencoes-estaduais` | CRUD subvenções estaduais |
| `CotacoesAgricolaController` | `api/cotacoes-agricolas` | CRUD + PDF + tipos solo |
| `ProdutosController` | `api/produtos` | CRUD + taxas + canais |
| `ApolicesController` | `api/apolices` | CRUD apólices |
| `EndossosController` | `api/endossos` | CRUD endossos |
| `SinistrosController` | `api/sinistros` | CRUD sinistros |
| `CotacoesController` | `api/cotacoes` | CRUD cotações multi-cálculo |
| `UsuariosController` | `api/usuarios` | CRUD usuários |
| `EstruturasController` | `api/estruturas-negocio` | (stub) |
| `ProdutosCanalController` | (sub-controller) | Vincular PA a produto |
| `ProdutosTaxasController` | (sub-controller) | CRUD taxas de produto |
| `PropostasBeneficiariosController` | (sub-controller) | Beneficiários da proposta |
| `PropostasDocumentosController` | (sub-controller) | Documentos da proposta |
| `PropostasFormaPagamentosController` | (sub-controller) | Formas de pagamento |
| `PropostasObservacoesController` | (sub-controller) | Observações |
| `PropostasOcorrenciasController` | (sub-controller) | Ocorrências |
| `PropostasQuestionarioController` | (sub-controller) | Questionário |
| `PropostasRiscosController` | (sub-controller) | Riscos vinculados |
| `PropostasSeguradosController` | (sub-controller) | Segurados |
| `PropostasStatusController` | (sub-controller) | Status |
| `PropostasVistoriaController` | (sub-controller) | Vistoria |

---

## Resumo

| Tipo | Contagem |
|------|---------|
| Page Controllers 🟢 OK | 22 |
| Page Controllers 🟡 MISMATCH | 4 |
| Page Controllers 🔵 DUPLICATA | 1 |
| API Controllers | 36 (incluindo sub-controllers) |
| **Total** | **63 controllers** |
