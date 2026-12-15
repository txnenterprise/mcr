# Monitoramento da Lavoura (Beta) — Documento de Análise e Plano de Implementação

> **Status:** Etapa 1 (MVP) concluída | Etapa 2+3 (Integração STAC) concluída
> **Documentos relacionados:**
> - [docs/analise-colecoes-cbers4a.md](./analise-colecoes-cbers4a.md) — Análise técnica das coleções CBERS-4A
> - [ARCHITECTURE_MAP.md](../ARCHITECTURE_MAP.md) — Arquitetura do sistema
> - [PROJECT_CONTEXT.md](../PROJECT_CONTEXT.md) — Contexto do projeto

## 1. Documentos Existentes Analisados

| Arquivo | Localização | Objetivo | Utilizado como referência? |
|---------|-------------|----------|---------------------------|
| `ARCHITECTURE_MAP.md` | Raiz do repo | Mapa de arquitetura, pipeline de request, DI, namespaces | Sim |
| `PROJECT_CONTEXT.md` | Raiz do repo | Visão geral do sistema, stack, controllers, services, regras | Sim |
| `CONTROLLER_MAPPING.md` | Raiz do repo | Mapeamento Controller → View, status de cada controller | Sim |
| `FLOW_MAPPING.md` | Raiz do repo | Fluxos de cada módulo (CRUD, login, dashboard, propostas) | Sim |
| `ORPHAN_VIEWS.md` | Raiz do repo | Views órfãs e controllers com view discovery quebrada | Sim |
| `TECH_DEBT.md` | Raiz do repo | Débitos técnicos conhecidos e checklist de correções | Sim |
| `AGENTS.md` | Raiz do repo | Config do projeto (VPS deploy) | Sim |
| `GOOGLE-MAPS-DRAWING-MANAGER.md` | Raiz do repo | Documentação do Google Maps Drawing Manager | Não (irrelevante) |
| `MISSING_FLOWS.md` | Raiz do repo | Fluxos não implementados | Não |
| `SESSION-CONTEXT.md` | Raiz do repo | Contexto de sessão anterior | Não |

**Conclusão:** Os 6 arquivos principais (`ARCHITECTURE_MAP`, `PROJECT_CONTEXT`, `CONTROLLER_MAPPING`, `FLOW_MAPPING`, `ORPHAN_VIEWS`, `TECH_DEBT`) são suficientes. Não há necessidade de criar novo documento de arquitetura. O documento `docs/monitoramento-lavoura.md` será criado apenas porque é especificamente solicitado pelo usuário e documenta o escopo deste módulo.

---

## 2. Resumo da Arquitetura

### Stack Confirmada
- **Backend:** .NET 7 (C#), ASP.NET Core MVC + WebAPI
- **ORM:** Entity Framework Core 7 + Npgsql (PostgreSQL 15)
- **Autenticação:** ASP.NET Core Identity + JWT Bearer (dual scheme via PolicyScheme `IdentityOrJwt`)
- **Frontend:** Razor Views, jQuery, Bootstrap 5, Select2, SweetAlert2, DataTables
- **Containerização:** Docker Compose (nginx-proxy + acme-companion + mcr-api + postgres)
- **Migrations:** Automáticas no startup (`db.Database.Migrate()`)

### Padrões de Código

#### Controllers (Page — MVC)
```
[Authorize]
public class XxxController : Controller
{
    private readonly IXxxService _service;

    public XxxController(IXxxService service) { _service = service; }

    [HttpGet] public async Task<IActionResult> Index(...)  → View(model)
    [HttpGet] public IActionResult Cadastrar()              → View(model)
    [HttpPost] [ValidateAntiForgeryToken] public async Task<IActionResult> Cadastrar(Model) → RedirectToAction("Index")
    [HttpGet] public async Task<IActionResult> Gerenciar(Guid id) → View(model)
    [HttpPost] [ValidateAntiForgeryToken] public async Task<IActionResult> Gerenciar(Model) → RedirectToAction("Index")
}
```

#### Controllers (API — REST)
```
[ApiController]
[Route("api/xxx")]
[Authorize]
public class XxxController : ControllerBase
{
    [HttpGet] [HttpPost] [HttpPut] [HttpDelete]
}
```

#### Services
- Interface em `Services/Interfaces/`
- Implementação em `Services/Implementations/`
- Injeção: `builder.Services.AddScoped<IXxxService, XxxService>()` no `Program.cs`
- Pattern: injecta `DbContextMCR`, retorna `Task<XxxEntity>` com `Sucesso` e `Mensagem`

#### Entities
- Localização: `Entities/`
- Todas têm `Guid Id`
- Propriedades `[NotMapped]`: `Sucesso`, `Mensagem`, `TotalItems`, `TotalPages`
- Naming: `XxxEntity`

#### DbContext
- Único: `DbContextMCR` em `Repository/DbContextMCR.cs`
- Herda de `IdentityDbContext<UsuarioEntity, IdentityRole<Guid>, Guid>`
- `DbSet<XxxEntity> Xxxts { get; set; }`
- Configuração via `IEntityTypeConfiguration` no `OnModelCreating`

#### Migrations
- Localização: `Migrations/`
- Padrão: `{Timestamp}_{MigrationName}.cs` + `.Designer.cs`
- Snapshot: `DbContextMCRModelSnapshot.cs`
- Geração: `dotnet ef migrations add {Name} --project MCR.API`

#### Views
- Localização: `Views/{ControllerName}/`
- ViewComponents em: `Views/{ControllerName}/Components/{ComponentName}/Default.cshtml`
- Componentes C#: `Components/{ControllerName}/{Name}ViewComponent.cs` (herda `BaseViewComponent`)

---

## 3. Componentes Reutilizáveis Disponíveis

| Componente | Caminho | Uso |
|------------|---------|-----|
| `BaseViewComponent` | `Components/BaseViewComponent.cs` | Base para ViewComponents |
| `LayoutLogoViewComponent` | `Components/Layout/` | Logo do parceiro no layout |
| `PropostasTimelineViewComponent` | `Components/Propostas/` | Timeline de status |
| `PropostasDocumentosUploadViewComponent` | `Components/Propostas/` | Upload de documentos |
| SweetAlert2 | `wwwroot/lib/sweetalert2/` | Alertas elegantes |
| Bootstrap 5 | `wwwroot/lib/bootstrap/` | UI framework |
| Bootstrap Icons | `wwwroot/lib/bootstrap-icons/` | Ícones |
| jQuery | `wwwroot/lib/jquery/` | Manipulação DOM |
| DataTables | `wwwroot/DataTables/` | Tabelas com paginação |
| Select2 | `wwwroot/lib/select2/` | Dropdowns enriquecidos |

---

## 4. Convenções Obrigatórias

1. **Entities:** `XxxEntity` em `Entities/`, com `Id (Guid)`, `[NotMapped] Sucesso/Mensagem`
2. **Services:** Interface `IXxxService` em `Services/Interfaces/`, impl em `Services/Implementations/`
3. **DI:** `builder.Services.AddScoped<IXxxService, XxxService>()` no `Program.cs`
4. **Controllers Page:** `[Authorize]`, herda `Controller`, injeta service via construtor
5. **Controllers API:** `[ApiController]`, `[Route("api/xxx")]`, herda `ControllerBase`
6. **ViewModels:** `Models/XxxModel.cs` ou `Models/ViewModels/XxxModel.cs`
7. **Views:** `Views/{ControllerName}/`, Razor com `@model` fortemente tipado
8. **ViewComponents:** `Components/{Area}/{Name}ViewComponent.cs` + `Views/{Area}/Components/{Name}/Default.cshtml`
9. **Routes API:** prefixo `api/`, plural, kebab-case (ex: `api/monitoring-configurations`)
10. **Routes Page:** nome do controller PascalCase (ex: `/Propriedade/Gerenciar/{id}`)
11. **Migrations:** geradas via `dotnet ef migrations add`
12. **JS:** inline nas views ou em `wwwroot/js/`, sem framework externo

---

## 5. Riscos Identificados

| Risco | Severidade | Mitigação |
|-------|-----------|-----------|
| View `Gerenciar.cshtml` já tem 731 linhas com JS complexo | Médio | Criar partial view dedicada para a aba de monitoramento |
| `PropriedadeService` não inclui `Include(Talhoes)` — Talhoes carregados separadamente | Baixo | O monitoramento não depende de Talhoes |
| Migrations automáticas no startup | Baixo | Usar `--project MCR.API` para gerar migration, sem impacto |
| Não existem testes automatizados | Médio | Testar manualmente cada endpoint após implementação |
| `PropriedadeController` não carrega dados de monitoramento na `Gerenciar` | Baixo | Adicionar chamada ao `IMonitoramentoService` no método `Gerenciar` |

---

## 6. Plano de Implementação — Etapa 1 (MVP)

### Fase 1: Entidades e Migration

**Arquivos a criar:**
- `Entities/MonitoringConfigurationEntity.cs`
- `Entities/MonitoringExecutionEntity.cs`
- `Entities/MonitoringAlertEntity.cs`

**Arquivos a modificar:**
- `Repository/DbContextMCR.cs` — adicionar 3 DbSets + configuração no `OnModelCreating`

**Migration:** `dotnet ef migrations add AddMonitoringTables --project MCR.API`

**Tabelas:**

```sql
-- MonitoringConfigurations
CREATE TABLE MonitoringConfigurations (
    Id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    PropertyId UUID NOT NULL REFERENCES Propriedades(Id),
    Enabled BOOLEAN NOT NULL DEFAULT false,
    UpdateFrequency TEXT,
    CloudLimit DECIMAL(5,2),
    CreatedAt TIMESTAMP NOT NULL DEFAULT NOW(),
    UpdatedAt TIMESTAMP
);

-- MonitoringExecutions
CREATE TABLE MonitoringExecutions (
    Id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    PropertyId UUID NOT NULL REFERENCES Propriedades(Id),
    ExecutionDate TIMESTAMP NOT NULL,
    Status TEXT NOT NULL,
    Satellite TEXT,
    CloudCover DECIMAL(5,2),
    AverageVegetationIndex DECIMAL(5,4),
    AffectedArea DECIMAL(10,2),
    Message TEXT,
    JsonStatistics TEXT,
    CreatedAt TIMESTAMP NOT NULL DEFAULT NOW()
);

-- MonitoringAlerts
CREATE TABLE MonitoringAlerts (
    Id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    ExecutionId UUID NOT NULL REFERENCES MonitoringExecutions(Id),
    Severity TEXT NOT NULL,
    Message TEXT NOT NULL,
    Viewed BOOLEAN NOT NULL DEFAULT false,
    CreatedAt TIMESTAMP NOT NULL DEFAULT NOW()
);
```

### Fase 2: Service Interface e Implementação

**Arquivos a criar:**
- `Services/Interfaces/IMonitoramentoService.cs`
- `Services/Implementations/MonitoramentoService.cs`

**Interface:**
```csharp
public interface IMonitoramentoService
{
    Task<MonitoringConfigurationEntity> ObterConfiguracaoAsync(Guid propertyId);
    Task<MonitoringConfigurationEntity> SalvarConfiguracaoAsync(MonitoringConfigurationEntity config);
    Task<MonitoringConfigurationEntity> AtivarMonitoramentoAsync(Guid propertyId);
    Task<MonitoringConfigurationEntity> DesativarMonitoramentoAsync(Guid propertyId);
    Task<IEnumerable<MonitoringExecutionEntity>> ObterExecucoesAsync(Guid propertyId, int page = 1, int pageSize = 10);
    Task<MonitoringExecutionEntity> ExecutarAnaliseAsync(Guid propertyId);
    Task<IEnumerable<MonitoringAlertEntity>> ObterAlertasAsync(Guid propertyId);
    Task<MonitoringAlertEntity> MarcarAlertaVisualizadoAsync(Guid alertId);
}
```

**Implementação:** Dados simulados (Mock) conforme especificado no MVP.

### Fase 3: DI Registration

**Arquivo a modificar:**
- `Program.cs` — adicionar: `builder.Services.AddScoped<IMonitoramentoService, MonitoramentoService>();`

### Fase 4: ViewModels

**Arquivo a criar:**
- `Models/MonitoramentoModel.cs`

```csharp
public class MonitoramentoModel
{
    public PropriedadeEntity Propriedade { get; set; }
    public MonitoringConfigurationEntity Configuracao { get; set; }
    public IList<MonitoringExecutionEntity> Execucoes { get; set; }
    public IList<MonitoringAlertEntity> Alertas { get; set; }
    public bool Sucesso { get; set; }
    public string Mensagem { get; set; }
}
```

### Fase 5: Controller

**Arquivo:** `Controllers/MonitoramentoController.cs`

**Endpoints:**
| Método | Rota | Ação |
|--------|------|------|
| GET | `/Monitoramento/ObterMonitoramento?propertyId=` | Partial view com dados reais + talhões + cenas |
| POST | `/Monitoramento/AtivarMonitoramento?propertyId=` | Ativa monitoramento |
| POST | `/Monitoramento/DesativarMonitoramento?propertyId=` | Desativa monitoramento |
| POST | `/Monitoramento/ExecutarAnalise?propertyId=` | Executa análise simulada (MVP) |
| POST | `/Monitoramento/MarcarAlertaVisualizado?alertId=` | Marca alerta como visto |
| POST | `/Monitoramento/BuscarCenasSatelite` | Busca cenas no STAC INPE |
| GET | `/Monitoramento/ObterCenas?propertyId=&talhaoId=` | Lista cenas salvas |

### Fase 6: Views

**Arquivos a criar:**
- `Views/Propriedade/_Monitoramento.cshtml` — partial view da aba

**Arquivo a modificar:**
- `Views/Propriedade/Gerenciar.cshtml` — adicionar aba "Monitoramento (Beta)" junto à aba de Talhões

**Estrutura da aba:**
```
🌱 Monitoramento (Beta)
├── Status: [Badge Ativo/Inativo]
├── Informações:
│   ├── Última atualização: {data}
│   ├── Última análise: {data}
│   ├── Próxima atualização: {data}
│   └── Observações: {texto}
├── Botões:
│   ├── [Ativar Monitoramento] (ou Desativar, conforme status)
│   └── [Atualizar Agora]
├── Histórico de Execuções (tabela)
│   ├── Data | Satélite | Cobertura Nuvem | NDVI | Área Afetada | Status
│   └── Paginação
└── Alertas (lista)
    ├── Severidade | Mensagem | Data | Visualizado
    └── Marcar como visualizado
```

### Fase 7: Validação

- Compilar: `dotnet build`
- Verificar rotas: acessar `/Propriedade/Gerenciar/{id}` e confirmar que aba aparece
- Verificar que funcionalidades existentes não foram alteradas
- Testar: Ativar/Desativar monitoramento, Atualizar Agora, visualizar histórico

---

## 7. Decisões Técnicas

| Decisão | Escolha | Motivo |
|---------|---------|--------|
| Controller dedicado vs adicionar no PropriedadeController | `MonitoramentoController` dedicado | Isolamento da feature (Open/Closed) |
| Partial View vs ViewComponent | Partial View | Aba é parte integrante da página Gerenciar, não componente reutilizável |
| Abstração do provedor satélite | `ISatelliteProvider` interface | Desacoplamento do INPE, permite trocar provedor no futuro |
| Parsing KML | `KmlHelper` estático | Sem dependência externa, KML é XML previsível |
| Persistência de cenas | Tabela `SatelliteScenes` | Armazenar apenas metadados, nunca imagens |
| DI do HttpClient | `AddHttpClient<ISatelliteProvider>` | Respeitar lifetime scoped, gerenciar conexões |
| Conversão KML → bbox | Extrair coordenadas do XML | Sem PostGIS, sem NetTopologySuite, sem bibliotecas extras |

---

## 8. Arquivos Criados/Modificados (Resumo)

### Novos (Etapa 2+3)

| Arquivo | Tipo | Descrição |
|---------|------|-----------|
| `Entities/SatelliteSceneEntity.cs` | Entity | Metadados de cenas satélite |
| `Services/Interfaces/ISatelliteProvider.cs` | Interface | Abstração para provedores de imagens |
| `Services/Implementations/CbersStacProvider.cs` | Service | Cliente STAC do INPE |
| `Helpers/KmlHelper.cs` | Utility | Conversão KML → bbox |
| `Migrations/{timestamp}_AddSatelliteScene.cs` | Migration | Tabela SatelliteScenes |

### Herdados da Etapa 1

| Arquivo | Tipo | Descrição |
|---------|------|-----------|
| `Entities/MonitoringConfigurationEntity.cs` | Entity | Configuração de monitoramento |
| `Entities/MonitoringExecutionEntity.cs` | Entity | Execução de análise |
| `Entities/MonitoringAlertEntity.cs` | Entity | Alerta de monitoramento |
| `Services/Interfaces/IMonitoramentoService.cs` | Interface | Contrato do service |
| `Services/Implementations/MonitoramentoService.cs` | Service | Implementação |
| `Models/MonitoramentoModel.cs` | ViewModel | Modelo para a view |
| `Controllers/MonitoramentoController.cs` | Controller | Endpoints de monitoramento |
| `Views/Propriedade/_Monitoramento.cshtml` | Partial View | UI da aba |

### Modificados

| Arquivo | Alteração |
|---------|-----------|
| `Repository/DbContextMCR.cs` | Adicionar DbSet de `SatelliteScenes` |
| `Program.cs` | Adicionar DI de `ISatelliteProvider` |

---

## 10. Pendências e Próximos Passos

### Etapa 2 — Integração com Cliente e Propriedade ✅ CONCLUÍDA

A aba de monitoramento agora exibe:
- Dados reais da propriedade (nome, município, área total, quantidade de talhões)
- Lista de talhões cadastrados com indicação de polígono disponível
- Validação: talhão precisa ter polígono KML antes de buscar imagens

### Etapa 3 — Integração CBERS-4A / STAC INPE ✅ CONCLUÍDA

> **Análise completa disponível em:** [docs/analise-colecoes-cbers4a.md](./analise-colecoes-cbers4a.md)

**Implementado:**
- `ISatelliteProvider` — interface abstrata para provedores de imagens
- `CbersStacProvider` — implementação para o catálogo STAC do INPE
- `KmlHelper` — conversão KML → bbox para consultas espaciais
- `SatelliteSceneEntity` — persistência de metadados de cenas encontradas
- Busca de imagens via UI com seleção de talhão, período e limite de nuvens
- Endpoints: `BuscarCenasSatelite`, `ObterCenas`

**Coleção utilizada:** `CB4A-MUX-L4-SR-1` (MUX 16m, Surface Reflectance, COG)

**Fluxo implementado:**
1. Usuário seleciona talhão + período + limite de nuvens
2. Backend lê KML do talhão → extrai bbox via `KmlHelper`
3. Backend chama STAC API (`POST /search`) com bbox + datetime
4. Filtra por `cloud_cover < limite`
5. Salva metadados em `SatelliteScenes` (sem armazenar imagens)
6. Exibe resultados na tabela de cenas

### Etapa 4 (futuro)
- Download temporário → Recorte → Processamento → Persistência → Remoção
- Worker Service para processamento em background
- NDVI e índices de vegetação (B7 Red + B8 NIR)

---

## 11. Documentos Relacionados

| Documento | Caminho | Descrição |
|-----------|---------|-----------|
| Análise Coleções CBERS-4A | `docs/analise-colecoes-cbers4a.md` | Análise técnica do catálogo STAC do INPE |
| Architecture Map | `ARCHITECTURE_MAP.md` | Arquitetura do sistema MCR |
| Project Context | `PROJECT_CONTEXT.md` | Contexto geral do projeto |
| Controller Mapping | `CONTROLLER_MAPPING.md` | Mapeamento Controller → View |
| Flow Mapping | `FLOW_MAPPING.md` | Fluxos de cada módulo |
| Tech Debt | `TECH_DEBT.md` | Débitos técnicos conhecidos |
