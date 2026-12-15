# ARCHITECTURE_MAP.md — Mapa de Arquitetura MCR

## Infraestrutura (Docker Compose)

```
┌─────────────────────────────────────────────────────┐
│                    VPS (Linux)                       │
│  ┌──────────┐  ┌──────────────┐  ┌────────────────┐ │
│  │  nginx   │──│ acme-companion │  │    postgres    │ │
│  │ (proxy)  │  │  (Let's Encrypt)│  │    (DB 15)     │ │
│  │ 80/443   │  └──────────────┘  │  │  127.0.0.1:5432│ │
│  └────┬─────┘                    │  └────────────────┘ │
│       │                         │        ↑            │
│       └────────────┬────────────┘────────┘            │
│                    │                                  │
│              ┌─────▼──────┐                          │
│              │  mcr-api   │                          │
│              │ (.NET 7)   │                          │
│              │ :80        │                          │
│              └────────────┘                          │
└──────────────────────────────────────────────────────┘
```

## Pipeline de Request

```
Browser → Nginx (HTTPS) → mcr-api (HTTP:80)
                            ├── ForwardedHeaders
                            ├── ExceptionMiddleware
                            ├── StaticFiles
                            ├── CORS
                            ├── Swagger
                            ├── Authentication (Identity/JWT)
                            │    └── Authorization
                            ├── MapControllers (API routes)
                            └── MapControllerRoute (MVC)
                                 └── {controller=Login}/{action=Index}/{id?}
```

## Autenticação — Dual Scheme

```
Request HTTP
  ├── Tem header "Authorization"? → JWT Bearer
  │    ├── Válido → ClaimsPrincipal
  │    └── Inválido → 401
  └── Não tem? → Cookie Identity
       ├── Válido → ClaimsPrincipal (redirect /Login/Authentication)
       └── Inválido → 401 → redirect /Login/Authentication
```

## Camadas da Aplicação

```
┌────────────────────────────────────────────────────┐
│                    Views (.cshtml)                  │
│           @model ViewModel + ViewBag               │
├────────────────────────────────────────────────────┤
│                Page Controllers (MVC)               │
│         [Authorize] Controller : Controller         │
├────────────────────────────────────────────────────┤
│              API Controllers (REST)                 │
│        [ApiController] ControllerBase              │
├────────────────────────────────────────────────────┤
│              Services (Interfaces)                  │
│     ICrudService / IDomainService / ISubService    │
├────────────────────────────────────────────────────┤
│            Services (Implementations)               │
│          Regras de negócio + ORM calls             │
├────────────────────────────────────────────────────┤
│              DbContextMCR (EF Core)                │
│           PostgreSQL via Npgsql                    │
├────────────────────────────────────────────────────┤
│                  PostgreSQL 15                      │
└────────────────────────────────────────────────────┘
```

## Mapa de Dependências entre Módulos

```
                    ┌────────────┐
                    │ Dashboard  │
                    │ (read-only)│
                    └─────┬──────┘
                          │ depende de
              ┌───────────┼───────────┐
              ▼           ▼           ▼
        ┌─────────┐ ┌─────────┐ ┌──────────┐
        │Propostas│ │Corretora│ │  Safra   │
        │ Status  │ │  Canal  │ │ Cultura  │
        └────┬────┘ │   PA    │ │Seguradora│
             │      └─────────┘ └──────────┘
             │
    ┌────────┼────────┬────────┬────────┐
    ▼        ▼        ▼        ▼        ▼
┌──────┐ ┌──────┐ ┌──────┐ ┌──────┐ ┌──────────┐
│Status│ │Doc.  │ │Obs.  │ │Ocorr.│ │Segurados │
└──────┘ └──────┘ └──────┘ └──────┘ └──────────┘

┌────────────────┐     ┌──────────────┐
│CotacaoAgricola │────▶│   Propostas  │
│ (formulário)   │     │  (geração)   │
└────────────────┘     └──────┬───────┘
                              │
                    ┌─────────┼──────────┐
                    ▼         ▼          ▼
              ┌─────────┐ ┌───────┐ ┌────────┐
              │ Apólices│ │Endosso│ │Sinistro│
              │(emitida)│ │(modif)│ │(comunic)│
              └─────────┘ └───────┘ └────────┘

┌──────────┐   ┌──────────┐   ┌──────────┐
│ Clientes │──▶│Propriedad│──▶│ Talhões  │
└──────────┘   └──────────┘   └──────────┘
```

## Fluxo de DI (Program.cs)

```csharp
builder.Services.AddScoped<Interface, Implementacao>();
// ~30 registros de serviços
// AddControllersWithViews + AddRazorRuntimeCompilation
// AddDbContext<DbContextMCR> (PostgreSQL)
// AddIdentity<UsuarioEntity, IdentityRole<Guid>>
// AddAuthentication (IdentityOrJwt + JwtBearer)
// AddSwaggerGen
// AddCors
```

## Relação Controller → Service → Repositório

### CRUD Cadastro (ex: Cultura)
```
CulturaController.Index()
  → ICulturaService.ObterTodosPaginadoAsync(...)
    → DbContextMCR.Culturas
      .Where(filtros)
      .OrderBy(...)
      .Skip/Take
      .ToList()
    → Retorna IEnumerable<CulturaEntity> com TotalPages
```

### Dashboard
```
DashboardController.Index()
  → IDashboardService.GetUserLevelAsync(User)
  → IDashboardService.GetInitialDataAsync(User)
  → IDashboardService.GetDashboardDataAsync(request, User)
    → Queries agregadas em Propostas, Corretoras, Canais, PA, Culturas, Safras
```

### Propostas (mais complexo)
```
PropostasController.Index()
  → IPropostasService.ObterTodosPaginadoAsync(request)
    → DbContextMCR.Propostas.Include(...).Where(...).OrderBy(...).ToList()

PropostasController.Cadastrar() (GET)
  → Carrega dados da CotacaoAgricola via service
  → Popula PropostasCadastrarDTO
  → Invoca ~18 ViewComponents via ViewComponent()

PropostasController.Cadastrar() (POST)
  → IPropostasService.GerarPropostaAsync(cotacaoId, userId)
  → Cria PropostasEntity + Vinculos

PropostasController.EnviarTransmissao()
  → IPropostasService.EnviarTransmissaoAsync(propostaId)
  → Atualiza status
```

## Mapa de Namespaces

```
MCR.API
├── Controllers          → MCR.API.Controllers
├── Entities             → MCR.API.Entities
├── Models               → MCR.API.Models
│   ├── ViewModels       → MCR.API.Models.ViewModels
│   └── Dashboard        → MCR.API.Models.Dashboard
├── Services
│   ├── Interfaces       → MCR.API.Services.Interfaces
│   └── Implementations  → MCR.API.Services.Implementations
├── Repository           → MCR.API.Repository
├── Middleware            → MCR.API.Middleware
├── Propostas/Domain/DTO → MCR.API.Propostas.Domain.DTO
├── CotacoesAgricola     → MCR.API.CotacoesAgricola.Domain.DTO
├── Usuario/Domain/DTO   → MCR.API.Usuario.Domain.DTO
├── Produto/Domain/DTO   → MCR.API.Produto.Domain.DTO
├── Components           → MCR.API.Components.*
└── Shared/Extensions    → MCR.API.Shared.Extensions
```
