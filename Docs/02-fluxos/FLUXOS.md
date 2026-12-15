# FLOW_MAPPING.md — Mapeamento de Fluxos

## 1. Fluxo de Login

```
Browser → GET /Login/Authentication
  → LoginController.Authentication()
    → Retorna View(AuthenticationModel)

Usuário → POST /Login/Authentication (email + senha)
  → LoginController.Authentication(AuthenticationModel)
    → SignInManager.PasswordSignInAsync()
    → Se sucesso:
      → Redireciona para /Dashboard ou returnUrl
    → Se falha:
      → Retorna View com mensagem de erro

API Request → POST /api/auth/login
  → AuthController.Login(LoginRequest)
    → UserManager.FindByEmailAsync()
    → UserManager.CheckPasswordAsync()
    → Gera JWT token
    → Retorna LoginResponse (token, expiração, user info)
```

## 2. Fluxo de Dashboard

```
GET /Dashboard
  → DashboardController.Index()
    → IDashboardService.GetUserLevelAsync(User)
      → Determina nível (Administrador, Corretor, etc.)
      → Define filtros disponíveis
    → IDashboardService.GetInitialDataAsync(User)
      → Carrega corretoras, canais, PA, culturas, safras
    → IDashboardService.GetDashboardDataAsync(request, User)
      → Query agregada de Propostas agrupadas por status
    → ViewBag.DashboardData = dados
    → View() → Dashboard/Index.cshtml

POST /Dashboard/GetDashboardTable (filtros)
  → DashboardController.GetDashboardTable(DashboardFilterRequest)
    → IDashboardService.GetDashboardDataAsync(request, User)
    → PartialView("_DashboardTable", data)

POST /Dashboard/GetDashboardSubtotal (filtros)
  → DashboardController.GetDashboardSubtotal(DashboardFilterRequest)
    → IDashboardService.GetDashboardDataAsync(request, User)
    → PartialView("_DashboardSubtotal", subtotal)
```

## 3. Fluxo de Cotação Agrícola (completo)

```
GET /CotacaoAgricola
  → CotacaoAgricolaPageController.Index()
    → Carrega lista paginada de cotações
    → View(CotacoesAgricolaEntity[])

GET /CotacaoAgricola/Cadastrar
  → CotacaoAgricolaPageController.Cadastrar()
    → View(CotacoesAgricolaCadastrarDTO)

POST /CotacaoAgricola/Cadastrar (form)
  → CotacaoAgricolaPageController.Cadastrar(dto)
    → ICotacoesAgricolaService.CadastrarAsync(entity)
    → Salva no banco
    → RedirectToAction("Index")

GET /CotacaoAgricola/Gerenciar/{id}
  → CotacaoAgricolaPageController.Gerenciar(id)
    → ICotacoesAgricolaService.ObterPorIdAsync(id)
    → View(CotacoesAgricolaCadastrarDTO) + ViewBag.CotacaoEntity

POST /CotacaoAgricola/GerarProposta/{id}
  → IPropostasService.GerarPropostaAsync(cotacaoId, userId)
    → Cria PropostasEntity com dados da CotacaoAgricola
    → Cria vinculos (PropostasProdutos)
    → Retorna proposta gerada
```

## 4. Fluxo de Propostas

```
GET /Propostas
  → PropostasPageController.Index()
    → IPropostasService.ObterTodosPaginadoAsync(request)
    → View(ObterPropostasPaginadoResponseDTO)

GET /Propostas/Cadastrar
  → PropostasPageController.Cadastrar()
    → View(PropostasCadastrarDTO)

POST /api/propostas/gerar/{cotacaoAgricolaId}
  → PropostasController.GerarProposta(cotacaoAgricolaId)
    → IPropostasService.GerarPropostaAsync(cotacaoId, userId)
    → Retorna proposta criada

POST /api/propostas/{id}/transmitir
  → PropostasController.EnviarTransmissao(id)
    → IPropostasService.EnviarTransmissaoAsync(id)
    → Atualiza status para "Aguardando transmissão"
    → Integração com seguradora (futuro)

GET /api/propostas/{id}/status-validacao
  → PropostasController.ObterStatusValidacao(id)
    → IPropostasService.ObterStatusValidacaoAsync(id)
    → Retorna status atual

GET /api/propostas/{id}/kml?talhaoId=X
  → PropostasController.ObterKmlTalhao(id, talhaoId)
    → IPropostasService.BaixarKmlTalhaoAsync(talhaoId)
    → Retorna arquivo KML
```

## 5. Fluxo de Cadastro CRUD (padrão genérico)

```
GET /{Entidade}
  → PageController.Index(pesquisa, pagina)
    → Service.ObterTodosPaginadoAsync(filtros, page, pageSize)
    → View(ViewModel) com lista + paginação

GET /{Entidade}/Cadastrar
  → PageController.Cadastrar()
    → View(ViewModel vazio)

POST /{Entidade}/Cadastrar
  → PageController.Cadastrar(ViewModel)
    → Service.CadastrarAsync(entity)
    → RedirectToAction("Index")

GET /{Entidade}/Gerenciar/{id}
  → PageController.Gerenciar(id)
    → Service.ObterPorIdAsync(id)
    → View(ViewModel com dados)

POST /{Entidade}/Gerenciar/{id}
  → PageController.Gerenciar(id, ViewModel)
    → Service.AtualizarAsync(entity)
    → RedirectToAction("Index")

POST /{Entidade}/Inativar/{id}
  → PageController.Inativar(id)
    → Service.InativarAsync(id)
    → RedirectToAction("Index")

POST /{Entidade}/Ativar/{id}
  → PageController.Ativar(id)
    → Service.AtivarAsync(id)
    → RedirectToAction("Index")
```

## 6. Fluxo de Cliente (mais complexo)

```
GET /Cliente
  → ClienteController.Index(filtros, page)
    → IClienteService.ObterTodosPaginadoAsync(filtros)
    → View(ClienteModel)

GET /Cliente/Cadastrar
  → ClienteController.Cadastrar()
    → View(ClienteModel vazio)

POST /Cliente/Cadastrar
  → ClienteController.Cadastrar(ClienteModel)
    → Salva ClienteEntity
    → Se CotacaoId presente, vincula cliente à cotação

POST /Cliente/CadastrarPropriedade
  → ClienteController.CadastrarPropriedade(PropriedadeEntity)
    → Salva Propriedade + VinculoPropriedadeCliente

POST /Cliente/CadastrarTalhao
  → ClienteController.CadastrarTalhao(TalhaoEntity + IFormFile)
    → Salva Talhao com imagem e KML

GET /Cliente/ObterClienteByCpf?cpf=X
  → IClienteService.ObterPorCpfAsync(cpf)

GET /Cliente/ObterClienteByNome?nome=X
  → IClienteService.PesquisarPorNomeAsync(nome)

GET /Cliente/ObterPropriedadeParaGerenciar?id=X
  → Retorna dados da propriedade com talhões

GET /Cliente/ObterTalhoesPropriedade?id=X
  → ITalhaoService.ObterPorPropriedadeAsync(id)

POST /Cliente/AtualizarPropriedade
  → ClienteController.AtualizarPropriedade(PropriedadeEntity)
    → Atualiza dados da propriedade
```

## 7. Fluxo de Talhão (com Google Maps)

```
GET /Talhao/Cadastrar
  → TalhaoController.Cadastrar()
    → Carrega ViewBag.Propriedades (SelectList)
    → View(TalhaoModel)

POST /Talhao/Cadastrar
  → TalhaoController.Cadastrar(TalhaoModel)
    → Salva TalhaoEntity com Imagem (base64) e KML
    → RedirectToAction("Index")

View Talhao/Cadastrar.cshtml:
  - Google Maps API para desenho do talhão
  - Upload de imagem (base64 via FileController)
  - Upload de KML
  - Lista de KMLs já enviados (ListaKmlFiles)
```

## 8. Fluxo de Propriedade

```
GET /Propriedade
  → PropriedadeController.Index()
    → IPropriedadeService.ObterTodosPaginadoAsync()
    → View(IList<PropriedadeEntity>)

GET /Propriedade/Cadastrar
  → PropriedadeController.Cadastrar()
    → View(PropriedadeModel)

POST /Propriedade/Cadastrar
  → PropriedadeController.Cadastrar(PropriedadeModel)
    → IPropriedadeService.CadastrarAsync(entity)
    → RedirectToAction("Index")
```

## 9. Fluxo de Apólices / Endossos / Sinistros

```
GET /Apolices
  → ApolicesPageController.Index()
    → Filtro: Status = "Apolice emitida"
    → View(ObterPropostasPaginadoResponseDTO)

GET /Endosso
  → EndossoController.Index()
    → Filtro: Status contém "Endosso"
    → View(ObterPropostasPaginadoResponseDTO)

GET /Sinistro
  → SinistroController.Index()
    → Filtro: Status contém "Sinistro"
    → View(ObterPropostasPaginadoResponseDTO)
```

## 10. Fluxo de Usuários

```
GET /Usuario
  → UsuarioPageController.Index()
    → IUsuarioService.ObterTodosPaginadoAsync()
    → View(UsuarioEntity[])

GET /Usuario/Cadastrar
  → UsuarioPageController.Cadastrar()
    → View()

POST /Usuario/Registrar
  → UsuarioPageController.Registrar(UsuarioCadastroDTO)
    → IUsuarioService.CadastrarAsync(entity, password, role)
    → Retorna JSON com resultado

POST /Usuario/Bloquear/{id}
  → UsuarioPageController.Bloquear(id)
    → IUsuarioService.BloquearAsync(id.ToString())
    → RedirectToAction("Index")

POST /Usuario/Desbloquear/{id}
  → UsuarioPageController.Desbloquear(id)
    → IUsuarioService.DesbloquearAsync(id.ToString())
    → RedirectToAction("Index")
```

## 11. Fluxo de Estrutura de Negócio

```
GET /EstruturaNegocio
  → EstruturaNegocioController.Index()
    → IUsuarioService.ObterTodosPaginadoAsync()
    → View(UsuarioEntity[])

Visão combinada de:
  - Canais por usuário
  - Pontos de Atendimento por canal
  - Hierarquia de liderados
```

## 12. Fluxo de Estrutura de Risco

```
GET /EstruturaRisco
  → EstruturaRiscoController.Index()
    → IPropostasService.ObterTodosPaginadoAsync()
    → View(EstruturaRiscoModel)

Lista propostas com:
  - Dados do cliente
  - Propriedades vinculadas
  - Talhões por propriedade
```

## 13. Fluxo de Documentos

```
POST /File/UploadFile
  → FileController.UploadFile(IFormFile)
    → Converte para base64
    → Retorna JSON com base64 + nome + tipo

POST /api/propostas/{id}/documentos (IFormFile)
  → PropostasController.SalvarDocumento
    → PropostasDocumentosService.UploadDocumentoAsync()

GET /api/propostas/documentos/{id}/download
  → PropostasController.DownloadDocumento(id)
    → PropostasDocumentosService.DownloadDocumentoAsync()
    → Retorna File()
```

## 14. Fluxo de Produtos e Taxas

```
GET /Produtos
  → ProdutosPageController.Index()
    → IProdutosService.ObterTodosPaginadoAsync()
    → View(ProdutosEntity[])

GET /Produtos/Cadastrar
  → ProdutosPageController.Cadastrar()
    → View(ProdutosViewModel)

GET /Produtos/Gerenciar/{id}
  → ProdutosPageController.Gerenciar(id)
    → IProdutosService.ObterPorIdAsync(id)
    → View(ProdutosViewModel) + ViewBag.Produto

POST /api/produtos/{id}/taxas
  → Adiciona taxa ao produto

POST /api/produtos/{id}/taxas/importar (CSV)
  → Importa taxas em lote via CSV

POST /api/produtos/{id}/canais
  → Vincula ponto de atendimento ao produto
```

## 15. Fluxo de Status de Proposta

```
POST /api/propostas/{id}/status
  → PropostasController.SalvarStatus(id, request)
    → PropostasStatusService.SalvarStatusAsync(...)
    → Cria PropostasStatusEntity com observação + anexo
    → Retorna status salvo

GET /api/propostas/status/{statusId}/download
  → PropostasController.DownloadAnexoStatus(statusId)
    → Retorna anexo do status
```

## 16. Fluxo de Ocorrências

```
POST /api/propostas/{id}/ocorrencias
  → PropostasController.SalvarOcorrencia(id, descricao, anexo)
    → PropostasOcorrenciaService.SalvarOcorrenciaAsync(...)
    → Cria ocorrência com anexo opcional

GET /api/propostas/ocorrencias/{ocorrenciaId}/download
  → PropostasController.DownloadAnexoOcorrencia(ocorrenciaId)
    → Retorna anexo da ocorrência
```

## Views → Controller → Service (completo)

| View | Controller | Service |
|---|---|---|
| `Dashboard/Index` | `DashboardController.Index` | `IDashboardService` |
| `Cliente/Index` | `ClienteController.Index` | `IClienteService` |
| `Cliente/Cadastrar` | `ClienteController.Cadastrar` | `IClienteService` |
| `Cliente/Gerenciar` | `ClienteController.Gerenciar` | `IClienteService` |
| `Talhao/Index` | `TalhaoController.Index` | `ITalhaoService` |
| `Talhao/Cadastrar` | `TalhaoController.Cadastrar` | `ITalhaoService` + `IPropriedadeService` |
| `Talhao/Gerenciar` | `TalhaoController.Gerenciar` | `ITalhaoService` |
| `Propriedade/Index` | `PropriedadeController.Index` | `IPropriedadeService` |
| `Propriedade/Cadastrar` | `PropriedadeController.Cadastrar` | `IPropriedadeService` |
| `Propriedade/Gerenciar` | `PropriedadeController.Gerenciar` | `IPropriedadeService` |
| `Beneficiario/Index` | `BeneficiarioController.Index` | `IBeneficiarioService` |
| `Beneficiario/Cadastrar` | `BeneficiarioController.Cadastrar` | `IBeneficiarioService` |
| `Beneficiario/Gerenciar` | `BeneficiarioController.Gerenciar` | `IBeneficiarioService` |
| `Canal/Index` | `CanalController.Index` | `ICanalService` |
| `Canal/Cadastrar` | `CanalController.Cadastrar` | `ICanalService` |
| `Canal/Gerenciar` | `CanalController.Gerenciar` | `ICanalService` |
| `PontoAtendimento/Index` | `PontoAtendimentoController.Index` | `IPontoAtendimentoService` |
| `PontoAtendimento/Cadastrar` | `PontoAtendimentoController.Cadastrar` | `IPontoAtendimentoService` |
| `PontoAtendimento/Gerenciar` | `PontoAtendimentoController.Gerenciar` | `IPontoAtendimentoService` |
| `Corretora/Index` | `CorretoraController.Index` | `ICorretoraService` |
| `Corretora/Cadastrar` | `CorretoraController.Cadastrar` | `ICorretoraService` |
| `Corretora/Editar` | `CorretoraController.Editar` | `ICorretoraService` |
| `Cultura/Index` | `CulturaController.Index` | `ICulturaService` |
| `Cultura/Cadastrar` | `CulturaController.Cadastrar` | `ICulturaService` |
| `Safra/Index` | `SafraController.Index` | `ISafraService` |
| `Safra/Cadastrar` | `SafraController.Cadastrar` | `ISafraService` |
| `Seguradora/Index` | `SeguradoraController.Index` | `ISeguradoraService` |
| `Seguradora/Cadastrar` | `SeguradoraController.Cadastrar` | `ISeguradoraService` |
| `SubvencaoFederal/Index` | `SubvencaoFederalController.Index` | `ISubvencaoFederalService` |
| `SubvencaoFederal/Cadastrar` | `SubvencaoFederalController.Cadastrar` | `ISubvencaoFederalService` |
| `SubvencaoEstadual/Index` | `SubvencaoEstadualController.Index` | `ISubvencaoEstadualService` |
| `SubvencaoEstadual/Cadastrar` | `SubvencaoEstadualController.Cadastrar` | `ISubvencaoEstadualService` |
| `Produtos/Index` | `ProdutosPageController.Index` | `IProdutosService` |
| `Produtos/Cadastrar` | `ProdutosPageController.Cadastrar` | `IProdutosService` |
| `Produtos/Gerenciar` | `ProdutosPageController.Gerenciar` | `IProdutosService` |
| `Propostas/Index` | `PropostasPageController.Index` | `IPropostasService` |
| `Apolices/Index` | `ApolicesPageController.Index` | `IPropostasService` |
| `Endosso/Index` | `EndossoController.Index` | `IPropostasService` |
| `Sinistro/Index` | `SinistroController.Index` | `IPropostasService` |
| `CotacaoAgricola/Index` | `CotacaoAgricolaPageController.Index` | `ICotacoesAgricolaService` |
| `CotacaoAgricola/Cadastrar` | `CotacaoAgricolaPageController.Cadastrar` | `ICotacoesAgricolaService` |
| `CotacaoAgricola/Gerenciar` | `CotacaoAgricolaPageController.Gerenciar` | `ICotacoesAgricolaService` |
| `EstruturaNegocio/Index` | `EstruturaNegocioController.Index` | `IUsuarioService` |
| `EstruturaRisco/Index` | `EstruturaRiscoController.Index` | `IPropostasService` |
| `Usuario/Index` | `UsuarioPageController.Index` | `IUsuarioService` |
| `Usuario/Cadastrar` | `UsuarioPageController.Cadastrar` | `IUsuarioService` |
| `Usuario/Editar` | `UsuarioPageController.Editar` | `IUsuarioService` |
