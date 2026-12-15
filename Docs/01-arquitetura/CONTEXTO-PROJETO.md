# PROJECT_CONTEXT.md — MCR Plataforma de Cotação Agrícola

## Visão Geral

### Objetivo do Sistema
Sistema web para gerenciamento de **cotações agrícolas (seguro rural)**, permitindo que corretores, canais e pontos de atendimento realizem cotações de seguro agrícola, emitam apólices, gerenciem endossos e sinistros.

### Problema que Resolve
Automatiza o fluxo de cotação → proposta → apólice → endosso → sinistro para seguro agrícola, eliminando processos manuais e integrando com múltiplas seguradoras.

### Principais Módulos
1. **Autenticação & Usuários** — Login, JWT, Identity, hierarquia de permissões
2. **Dashboard** — KPIs, gráficos, filtros por corretora/canal/cultura/safra
3. **Cadastros Base** — Cliente, Propriedade, Talhão, Beneficiário
4. **Cotações Agrícolas** — Cadastro, cálculos, PDF, insucesso
5. **Propostas / Apólices** — Geração, transmissão, status, documentos
6. **Endossos** — Modificação de apólices emitidas
7. **Sinistros** — Comunicação e acompanhamento
8. **Produtos** — Cadastro de produtos, taxas, canais vinculados
9. **Taxonomia** — Safra, Cultura, Seguradora, Subvenção Federal/Estadual
10. **Estrutura** — Canais, Pontos de Atendimento, Corretoras
11. **Usuários & Permissões** — Cadastro, bloqueio, hierarquia de acesso

### Fluxo Principal do Usuário
```
Login → Dashboard → Cotação Agrícola (Cadastrar)
                   ↓
              Proposta (Gerar)
                   ↓
         Transmissão → Seguradora
                   ↓
           Apólice Emitida
                   ↓
         Endosso / Sinistro
```

---

## Arquitetura

### Stack Tecnológica
- **Backend**: .NET 7 (C#), ASP.NET Core MVC + WebAPI
- **ORM**: Entity Framework Core 7 + Npgsql (PostgreSQL)
- **Autenticação**: ASP.NET Core Identity + JWT Bearer (duplo esquema)
- **Frontend**: Razor Pages, jQuery, Bootstrap, Select2, SweetAlert2
- **Database**: PostgreSQL 15
- **Proxy**: Nginx (Docker - nginxproxy/nginx-proxy)
- **SSL**: Let's Encrypt (acme-companion)
- **Containerização**: Docker + Docker Compose
- **VPS**: Servidor Linux (Ubuntu/Debian) em nuvem

### Estrutura de Pastas
```
MCR.API/
├── Components/           # ViewComponents (Layout, Propostas, Usuarios)
├── Controllers/
│   ├── *.cs              # Page Controllers (MVC - retornam Views)
│   └── *Controller.cs    # API Controllers (retornam JSON)
├── CotacoesAgricola/
│   └── Domain/DTO/
├── DTOs/                 # Auth DTOs
├── Entities/             # EF Core entities (modelos do banco)
├── Middleware/            # ExceptionMiddleware
├── Migrations/           # EF Core migrations
├── Models/
│   ├── Dashboard/        # Dashboard models
│   ├── ViewModels/       # ViewModels dos CRUDs
│   └── *.cs              # Outros models
├── Produto/Domain/DTO/
├── Propostas/Domain/DTO/
├── Repository/           # DbContextMCR
├── Services/
│   ├── Implementations/  # Implementações dos serviços
│   └── Interfaces/       # Interfaces dos serviços
├── Shared/Extensions/    # Extension methods
├── Usuario/Domain/DTO/
├── Views/                # Razor views
├── wwwroot/              # Arquivos estáticos
├── Dockerfile
├── MCR.API.csproj
└── Program.cs
```

### Controllers

#### Page Controllers (MVC) — retornam Views
| Controller | Rotas | Funcionalidade |
|---|---|---|
| `LoginController` | `/Login` | Login com Identity + JWT |
| `DashboardController` | `/Dashboard` | Dashboard com KPIs |
| `ClienteController` | `/Cliente` | CRUD Clientes |
| `PropriedadeController` | `/Propriedade` | CRUD Propriedades |
| `TalhaoController` | `/Talhao` | CRUD Talhões |
| `BeneficiarioController` | `/Beneficiario` | CRUD Beneficiários |
| `CanalController` | `/Canal` | CRUD Canais |
| `PontoAtendimentoController` | `/PontoAtendimento` | CRUD Pontos de Atendimento |
| `CorretoraController` | `/Corretora` | CRUD Corretoras |
| `CulturaController` | `/Cultura` | CRUD Culturas |
| `SafraController` | `/Safra` | CRUD Safras |
| `SeguradoraController` | `/Seguradora` | CRUD Seguradoras |
| `SubvencaoFederalController` | `/SubvencaoFederal` | CRUD Subvenções Federais |
| `SubvencaoEstadualController` | `/SubvencaoEstadual` | CRUD Subvenções Estaduais |
| `ProdutosPageController` | `/Produtos` | CRUD Produtos |
| `PropostasPageController` | `/Propostas` | Listagem de propostas |
| `ApolicesPageController` | `/Apolices` | Listagem de apólices |
| `EndossoController` | `/Endosso` | Listagem de endossos |
| `SinistroController` | `/Sinistro` | Listagem de sinistros |
| `CotacaoAgricolaPageController` | `/CotacaoAgricola` | CRUD Cotações Agrícolas |
| `UsuarioPageController` | `/Usuario` | CRUD Usuários |
| `EstruturaNegocioController` | `/EstruturaNegocio` | Estrutura de negócio |
| `EstruturaRiscoController` | `/EstruturaRisco` | Estrutura de risco |
| `HomeController` | `/Home` | Páginas estáticas |
| `FileController` | `/File` | Upload de arquivos |

#### API Controllers — retornam JSON
| Controller | Rota | Funcionalidade |
|---|---|---|
| `AuthController` | `api/auth` | Login JWT |
| `DashboardApiController` | `api/dashboard` | Dados do dashboard |
| `PropostasController` | `api/propostas` | CRUD Propostas + sub-recursos |
| `ClientesController` | `api/clientes` | CRUD Clientes |
| `PropriedadesController` | `api/propriedades` | CRUD Propriedades |
| `TalhoesController` | `api/talhoes` | CRUD Talhões |
| `SeguradorasController` | `api/seguradoras` | CRUD Seguradoras |
| `SafrasController` | `api/safras` | CRUD Safras |
| `CulturasController` | `api/culturas` | CRUD Culturas |
| `CanaisController` | `api/canais` | CRUD Canais |
| `PontosAtendimentoController` | `api/pontos-atendimento` | CRUD Pontos de Atendimento |
| `CorretorasController` | `api/corretoras` | CRUD Corretoras |
| `BeneficiariosController` | `api/beneficiarios` | CRUD Beneficiários |
| `SubvencoesFederaisController` | `api/subvencoes-federais` | CRUD Subvenções Federais |
| `SubvencoesEstaduaisController` | `api/subvencoes-estaduais` | CRUD Subvenções Estaduais |
| `CotacoesAgricolaController` | `api/cotacoes-agricolas` | CRUD Cotações Agrícolas |
| `ProdutosController` | `api/produtos` | CRUD Produtos + taxas |
| `ApolicesController` | `api/apolices` | CRUD Apólices |
| `EndossosController` | `api/endossos` | CRUD Endossos |
| `SinistrosController` | `api/sinistros` | CRUD Sinistros |
| `SinistrosController` | `api/sinistros` | Listagem sinistros |
| `CotacoesController` | `api/cotacoes` | CRUD Cotações (multi-cálculo) |
| `UsuariosController` | `api/usuarios` | CRUD Usuários |

### Services

Todos os serviços seguem o padrão de interface + implementação, registrados como `Scoped` no `Program.cs`:

**CRUD Cadastro Services** (interfaces em `ICrudCadastroServices.cs`):
- `ICulturaService`, `ISafraService`, `ISeguradoraService`, `ISubvencaoFederalService`, `ISubvencaoEstadualService`
- `ICorretoraService`, `ICanalService`, `IPontoAtendimentoService`, `IBeneficiarioService`
- `IUsuarioService`, `IPropriedadeService`, `ITalhaoService`
- Todos implementam `ObterTodosPaginadoAsync(...)`, `ObterPorIdAsync(...)`, `CadastrarAsync(...)`, `AtualizarAsync(...)`, `InativarAsync(...)`, `AtivarAsync(...)`

**Domain Services**:
- `IDashboardService` — Dados agregados do dashboard
- `ICotacaoService` — Cotação multi-cálculo
- `ICotacoesAgricolaService` — Cotação agrícola
- `IPropostasService` — Propostas + transmissão + status
- `IProdutosService` — Produtos + taxas + canais
- `IClienteService` — Clientes + propriedades + talhões
- `IBancoService` — Lista de bancos
- `IEstruturaNegocioService` — Pesquisa estrutura de negócio
- `IUsuarioEstruturaNegocioService` — Permissões do usuário

**Sub-entity Services** (interfaces em `ISubEntityServices.cs`):
- `IPropostasBeneficiariosService` | `IPropostasDocumentosService`
- `IPropostasFormaPagamentosService` | `IPropostasObservacoesService`
- `IPropostasOcorrenciaService` | `IPropostasQuestionarioService`
- `IPropostaRiscoService` | `IPropostaSeguradoService`
- `IPropostasStatusService` | `IProdutosTaxasService`
- `IProdutosCanalService` | `IPropostasTimelineService`
- `IPropostasVistoriaService`

### Repositories
- `DbContextMCR` (único DbContext, localizado em `Repository/`)
- Herda de `DbContext` do EF Core
- Configurado para PostgreSQL via Npgsql
- QueryTrackingBehavior = NoTracking (read-only por padrão)

### DTOs
- `DTOs/AuthDtos.cs` — LoginRequest/Response, ForgotPassword, ResetPassword, ChangePassword
- `Propostas/Domain/DT`O — ObterPropostasPaginadoRequest/Response, PropostaItemDTO, PropostasCadastrarDTO
- `CotacoesAgricola/Domain/DTO/` — CotacoesAgricolaCadastrarDTO
- `Usuario/Domain/DTO/` — UsuarioCadastroDTO, UsuarioAlterarDTO
- `Produto/Domain/DTO/` — ProdutosViewModel

### Models/Entities
**Core entities (~85 arquivos)** com `Id (Guid)`, `Sucesso (bool)`, `Mensagem (string)`, `TotalItems (int)`, `TotalPages (int)` como propriedades `[NotMapped]`.

**Principais entidades:**
- `UsuarioEntity : IdentityUser<Guid>`
- `ClienteEntity` — Dados pessoais + endereço + bancários
- `PropriedadeEntity` — Nome, endereço, área total
- `TalhaoEntity` — Nome, área, coordenadas, tipo solo
- `CotacoesAgricolaEntity` — Cotação agrícola completa
- `PropostasEntity` — Proposta completa com vinculos
- `ProdutosEntity` — Produtos de seguro
- `SafraEntity`, `CulturaEntity`, `SeguradoraEntity`
- `SubvencaoFederalEntity`, `SubvencaoEstadualEntity`
- `CanalEntity`, `CorretoraEntity`, `PontoAtendimentoEntity`
- `BeneficiarioEntity`
- + dezenas de entidades de relacionamento (PropostasDocumentos, PropostasStatus, etc.)

### Middlewares
- `ExceptionMiddleware` — Captura exceções e retorna JSON padronizado `ApiResponse<object>.Fail(message)`
  - UnauthorizedAccessException → 401
  - KeyNotFoundException → 404
  - ArgumentException → 400
  - InvalidOperationException → 409
  - Exception genérica → 500

### Configurações (Program.cs)
- Cultura pt-BR global
- PostgreSQL via `TXNEnterpriseInsuranceQuoteContext`
- Identity + JWT dual scheme
- Razor Runtime Compilation
- Swagger com suporte JWT Bearer
- CORS configurável
- ForwardedHeaders para proxy reverso
- Health check em `/health`
- Migração automática + seed de roles no startup

### Integrações Externas
- **PostgreSQL 15** — banco de dados
- **Let's Encrypt** — SSL automático via acme-companion
- **Nginx Proxy** — proxy reverso e SSL termination
- **JWT** — autenticação de API
- **Google Maps API** — visualização de talhões no mapa (chave configurável)

---

## Frontend

### Estrutura de Views
```
Views/
├── _ViewImports.cshtml
├── _ViewStart.cshtml
├── Shared/
│   ├── _Layout.cshtml
│   ├── _LayoutLogin.cshtml
│   ├── _DashboardMenu.cshtml
│   ├── *parciais de modal*
│   └── Components/
├── Apolices/
├── Beneficiario/
├── Canal/
├── Cliente/
├── Corretora/
├── Cotacao/
├── CotacaoAgricola/
├── Cultura/
├── Dashboard/
├── Endosso/
├── EstruturaNegocio/
├── EstruturaRisco/
├── Home/
├── Login/
├── PontoAtendimento/
├── Produtos/
├── Propriedade/
├── Propostas/
├── Safra/
├── Seguradora/
├── Sinistro/
├── SubvencaoEstadual/
├── SubvencaoFederal/
├── Talhao/
├── Usuario/
└── UsuarioPage/
```

### Componentes Reutilizáveis
- `LayoutLogoViewComponent` — Logo do parceiro no layout
- `CotacaoAgricolaDadosAtendimentoViewComponent` — Dados de atendimento na cotação
- `PropostasDocumentosUploadViewComponent` — Upload de documentos
- `PropostasSeguradosViewComponent` — Segurados da proposta
- `PropostasTimelineViewComponent` — Timeline de status
- `PropostasVistoriaViewComponent` — Vistoria
- `UsuarioCadastroViewComponent` — Cadastro de usuário com hierarquia

### Rotas (Frontend)
- Convenção MVC: `{controller=Login}/{action=Index}/{id?}`
- Rotas nomeadas para `Propostas`, `Produtos`, `Apolices`, `CotacaoAgricola`, `Usuario` via `[Route("...")]`

### Estado Global
- Autenticação via Cookie (Identity) para páginas MVC
- Autenticação via JWT Bearer para API calls
- ViewBag/ViewData compartilhados via `_Layout.cshtml`

### Fluxo de Navegação
```
Login → Dashboard (home)
  ├── Cotações Agrícolas
  │    ├── Cadastrar → Cliente → Propriedade → Talhão → Cálculo
  │    └── Gerenciar → Editar / Gerar Proposta
  ├── Propostas → Transmitir → Acompanhar Status
  ├── Apólices → Visualizar
  ├── Endossos → Solicitar / Acompanhar
  ├── Sinistros → Comunicar / Acompanhar
  ├── Clientes → Cadastrar / Gerenciar
  ├── Propriedades → Cadastrar / Gerenciar
  ├── Talhões → Cadastrar / Gerenciar
  ├── Produtos → Cadastrar / Gerenciar / Taxas
  ├── Cadastros Base
  │    ├── Safras / Culturas / Seguradoras
  │    ├── Subvenção Federal / Estadual
  │    ├── Canais / Pontos de Atendimento
  │    ├── Corretoras / Beneficiários
  │    └── Usuários
  ├── Estrutura de Negócio
  ├── Estrutura de Risco
  └── Configurações
```

---

## Backend

### Endpoints por Módulo

#### Autenticação
- `POST /api/auth/login` — Login (retorna JWT)
- `POST /api/auth/logout` — Logout
- `POST /api/auth/forgot-password` — Esqueci senha
- `POST /api/auth/reset-password` — Resetar senha
- `POST /api/auth/change-password` — Alterar senha
- `GET /api/auth/me` — Dados do usuário logado

#### Dashboard
- `GET /api/dashboard/user-level` — Nível de acesso do usuário
- `GET /api/dashboard/initial-data` — Dados iniciais (filtros)
- `POST /api/dashboard/pontos-atendimento` — PA por canais
- `POST /api/dashboard/data` — Dados do dashboard

#### Propostas (sub-recursos)
- `GET/POST/PUT/DELETE` para: beneficiários, documentos, observações, ocorrências, status, riscos, segurados, questionário, formas pagamento, vistoria

### Regras de Negócio

#### Hierarquia de Permissões (Roles)
```
Administrador (full access)
  └── Gerencia: Gestor do Canal, Corretor, Consultor, Assistente
Corretor
  └── Gerencia: Gestor do Canal, Consultor, Assistente
Gestor do Canal
  └── Gerencia: Consultor, Assistente
Consultor
  └── Gerencia: Assistente
Assistente (não gerencia ninguém)
```

#### Fluxo de Cotação → Proposta
1. Cadastrar cotação agrícola (dados do cliente, propriedade, talhões)
2. Calcular prêmio com base em subvenções e taxas
3. Gerar proposta a partir da cotação
4. Transmitir proposta para a seguradora
5. Acompanhar status (pendência, aceita, recusada)
6. Apólice emitida → Endosso / Sinistro

### Dependências entre Módulos
```
CotacaoAgricola → Cliente → Propriedade → Talhao
                → Cultura/Safra → Produto → Taxas
                → SubvencaoFederal/Estadual
                → Seguradora

Propostas → CotacaoAgricola
          → Cliente
          → Produto
          → Status / Documentos / Ocorrências
          → Segurados / Beneficiários / Riscos
          → Vistoria / Questionário

Dashboard → Propostas → Status
          → Corretora → Canal → PontoAtendimento
          → Cultura / Safra / Seguradora
```

### Processos Assíncronos
- Nenhum processo assíncrono (filas, jobs, background services) implementado neste projeto

### Cache
- Nenhum cache implementado

---

## Banco de Dados

### Entidades Principais
```
Usuario (IdentityUser<Guid>)
  └── 1:N CotacoesAgricola (criador)
  └── 1:N Propostas (criador)
  └── N:N Canal (UsuarioCanal)
  └── N:N PontoAtendimento (UsuarioPontoAtendimento)
  └── N:N EstruturaNegocio

Cliente
  └── 1:N CotacoesAgricola
  └── 1:N Propostas
  └── N:N Propriedade (VinculoPropriedadeCliente)
  └── N:N CotacaoAgricolaProposta

Propriedade
  └── 1:N Talhao
  └── N:N Cliente (VinculoPropriedadeCliente)

Talhao
  └── N:N Proposta (PropostasClientePropriedadesTalhoes)

CotacaoAgricola
  └── 1:1 Proposta (CotacoesAgricolaProposta)
  └── 1:N Status (CotacoesAgricolaStatus)
  └── N:N TipoSolo / ClassificacaoSolo

Proposta
  └── 1:N PropostasStatus
  └── 1:N PropostasDocumentos
  └── 1:N PropostasObservacoes
  └── 1:N PropostasOcorrencias
  └── 1:N PropostasSegurados
  └── 1:N PropostasBeneficiarios
  └── 1:N PropostasQuestionario
  └── 1:N PropostasRiscos
  └── 1:N PropostasFormaPagamentos

Produto
  └── 1:N ProdutosTaxas
  └── N:N PontoAtendimento (ProdutosCanalPontoAtendimento)

Cultura → CulturaMaturacao → CulturaMaturacaoVariedade
Safra
Seguradora
SubvencaoFederal / SubvencaoEstadual
Corretora → Canal → PontoAtendimento
```

### Fluxos Importantes de Persistência
- **Cotação → Proposta**: `CotacoesAgricolaEntity` → geração via `PropostasService.GerarPropostaAsync()` → cria `PropostasEntity` + vincula `PropostasProdutos`
- **Transmissão**: `PropostasService.EnviarTransmissaoAsync()` → atualiza status
- **Upload Documentos**: `PropostasDocumentosService.UploadDocumentoAsync()` → salva no banco como byte[]
- **Status**: Cada transição de status gera registro em `PropostasStatusEntity`

---

## Regras Importantes

### Convenções do Projeto
- **Nomenclatura**: PascalCase para classes, camelCase para parâmetros, Properties em PascalCase
- **Views**: `@model` com ViewModel específico (em `Models/ViewModels/`)
- **Controllers**: Page Controllers sem sufixo (ex: `ClienteController`), API Controllers com sufixo (ex: `ClientesController`)
- **Services**: Interface em `Interfaces/`, implementação em `Implementations/`
- **Rotas**:
  - API: sempre prefixadas com `api/` + plural + kebab-case
  - Page: sem prefixo, nome do controller em PascalCase
- **Entidades**: todas herdam de `object` com `Id (Guid)`, `Sucesso (bool)`, `Mensagem (string)` como `[NotMapped]`
- **Views**: Razor com `@using` + `@model`, Bootstrap 5, jQuery

### Padrões Utilizados
- **Repository Pattern**: via `DbContextMCR` (EF Core)
- **Service Layer**: interfaces + implementações registradas via DI
- **MVC + API dual**: Page Controllers (View) + API Controllers (JSON)
- **ViewComponent**: componentes reutilizáveis de UI
- **Partial Views**: `_partial.cshtml` para sub-partes de páginas
- **Identity + JWT**: Cookie para páginas, Bearer para API
- **Policy Scheme**: `IdentityOrJwt` — seleciona automático baseado na presença de header `Authorization`

### Dependências Críticas
- **PostgreSQL 15** — única base de dados
- **Npgsql** — driver PostgreSQL + Legacy Timestamp Behavior
- **ASP.NET Core Identity** — todo o gerenciamento de usuários
- **Docker + nginx-proxy** — infraestrutura de deploy
- **Let's Encrypt** — certificados SSL

### Pontos Frágeis
1. **Data Protection Keys**: Não persistem entre restart de container — `CryptographicException` no antiforgery token após restart
2. **Views com `@model` incorreto**: Muitas views têm `@model Entity` mas acessam propriedades de ViewModel wrapper — causa `CS1061` em runtime
3. **Modelos duplicados**: `DashboardDataResponse` definido em 2 namespaces (`Models.Dashboard` e `Services.Interfaces`)
4. **BaseController vazio**: No novo projeto, `BaseController` não injeta `IParametrizacaoMultiCalculoParceiroService` — mas views podem depender de ViewData que não é setado
5. **Sem cache**: Nenhuma camada de cache implementada (pode impactar performance em produção)
6. **Sem background jobs**: Processos demorados (transmissão, geração de PDF) são síncronos
7. **Antiforgery**: Erros de descriptografia após restart — impacto em POSTs

### Débitos Técnicos
1. **Views herdadas do projeto antigo com namespace incorreto**: Muitas views usam `@model MCR.API.Entities.XxxEntity` mas foram escritas para um wrapper — várias já corrigidas, outras podem ter o mesmo problema
2. **ViewModels inconsistentes**: `ClienteModel` teve que receber propriedades extras (`ObjectImagemCPF`, `ObjectImagemRG`, etc.) que estavam no projeto antigo
3. **`EstruturaRiscoModel` duplicado**: Existia em `MCR.API.Models` e `MCR.API.Models.ViewModels` — resolvido unificando em ViewModels
4. **Namespace antigo no `DashboardModels.cs`**: Estava como `TXNEnterprise.InsuranceQuote.Portal.Models.Dashboard` — corrigido para `MCR.API.Models.Dashboard`
5. **Encoding corrompido**: 65 arquivos .cshtml estavam em Windows-1252 com bytes inválidos para UTF-8 — foram corrigidos
6. **Controllers CRUD sem lógica**: Vários page controllers foram inicialmente criados como stubs vazios — foram populados com injeção de serviços

### Acoplamentos Importantes
- **Propostas ↔ API de seguradoras**: Transmissão de propostas depende de integração externa (não implementada neste projeto)
- **Cotação Agrícola ↔ Proposta**: Geração de proposta depende da cotação — acoplamento forte
- **Dashboard ↔ Propostas + Corretora + Canal + Cultura + Safra**: Consulta agregada de múltiplas tabelas
- **Views ↔ ViewModels específicos**: Cada view tem um ViewModel fortemente tipado — mudanças no ViewModel quebram a view em runtime
