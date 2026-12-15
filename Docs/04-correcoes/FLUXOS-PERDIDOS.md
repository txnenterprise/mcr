# MISSING_FLOWS.md — Fluxos Perdidos na Refatoração

## Critério de Classificação
- **🔴 Crítico**: Funcionalidade mencionada no menu/UI mas sem endpoint funcional
- **🟡 Importante**: Funcionalidade necessária para operação do sistema
- **🟢 Melhoria**: Funcionalidade útil mas não bloqueante

---

## 🔴 Fluxo 1 — Cotação Multi-Cálculo (Cotacao)

**Views afetadas:**
- `Cotacao/Index.cshtml` (menu → cotação)
- `Cotacao/NovaCotacao.cshtml`
- `Cotacao/EnviarCotacao.cshtml`
- `Cotacao/Visualizar.cshtml`
- `Cotacao/VisualizarCotacao.cshtml`
- `Cotacao/RelatorioDemonstrativoCotacao.cshtml`
- `Cotacao/DashboardGeral.cshtml`

**Controller ausente:** `CotacaoController`
**Origem legado:** `CotacaoController.cs` — 2875 linhas, herdava BaseController

**Fluxo perdido:**
```
Menu → Cotação → Nova Cotação
    → Selecionar seguradora (multi-cálculo)
    → Dados do bem → Coberturas → Condição Comercial
    → Enviar para múltiplas seguradoras
    → Visualizar retornos → Efetivar cotação
    → Gerar relatório PDF
    → Dashboard geral de cotações
```

**Complexidade:** 🔴 Alta (~30 ações, 7 views, integração com seguradoras)
**Sugestão:** Priorizar refatoração deste fluxo após estabilização dos CRUDs base

---

## 🔴 Fluxo 2 — Gestão de Usuários (Usuario)

**Views afetadas (6 principais + 2 components):**
- `Usuario/Index.cshtml` → listagem com paginação
- `Usuario/Cadastrar.cshtml` → formulário com hierarquia
- `Usuario/Editar.cshtml` → alteração de dados
- `Usuario/Bloquear.cshtml` → confirmar bloqueio
- `Usuario/Desbloquear.cshtml` → confirmar desbloqueio
- `Usuario/ChangePassword.cshtml` → alterar senha

**Controller problemático:** `UsuarioPageController` (mismatch de view discovery)
**Origem legado:** `UsuarioController.cs` — 349 linhas

**Serviços existentes:** `IUsuarioService` já registrado com `CadastrarAsync`, `BloquearAsync`, `DesbloquearAsync`, `ChangePasswordAsync` — ✅ serviços prontos

**Correção necessária:**
1. Renomear `UsuarioPageController` para `UsuarioController`
2. OU adicionar caminho explícito nos `return View()` → `return View("~/Views/Usuario/Index.cshtml", model)`

**Complexidade:** 🟢 Baixa (apenas ajuste de view discovery)

---

## 🟡 Fluxo 3 — Gestão de Canal por Usuário (UsuarioCanal)

**Views afetadas:**
- `UsuarioCanal/Index.cshtml` — tabela com canais vinculados a usuários
- `UsuarioCanal/Cadastrar.cshtml` — vincular canal a usuário
- `UsuarioCanal/Gerenciar.cshtml` — gerenciar vínculo

**Controller ausente:** Nenhum
**Origem legado:** `UsuarioCanalController.cs` (BaseController) — 117 linhas

**Importância:** Essencial para a hierarquia de permissões — sem isso, usuários não podem ser associados a canais específicos.

**Sugestão:** Criar `UsuarioCanalController` (MVC) reaproveitando `IEstruturaNegocioService` e `IUsuarioService`

---

## 🟡 Fluxo 4 — Gestão de PA por Usuário (UsuarioPontoAtendimento)

**Views afetadas:**
- `UsuarioPontoAtendimento/Index.cshtml`
- `UsuarioPontoAtendimento/Cadastrar.cshtml`
- `UsuarioPontoAtendimento/Gerenciar.cshtml`

**Controller ausente:** Nenhum
**Origem legado:** `UsuarioPontoAtendimentoController.cs` (BaseController) — 125 linhas

**Importância:** Mesma hierarquia — sem isso, usuários não podem ser associados a pontos de atendimento.

---

## 🟡 Fluxo 5 — Configurações de Sistema (Configuration)

**Views afetadas:**
- `Configuration/EmailSetting.cshtml` — Configuração de servidor SMTP
- `Configuration/MicrosoftAD.cshtml` — Configuração de login via Microsoft AD

**Controller ausente:** Nenhum
**Origem legado:** `ConfigurationController.cs` — 78 linhas

**Serviços existentes:** `IEmailConfigurationService` e `IMicrosoftAdConfigurationService` em `IInfraServices.cs` — ✅ serviços prontos

**Sugestão:** Criar `ConfigurationController` (MVC) — relativamente simples pois serviços já existem

---

## 🟢 Fluxo 6 — Login Seguradora (LoginSeguradora)

**Views afetadas:**
- `LoginSeguradora/LoginSeguradora.cshtml`

**Controller ausente:** Nenhum
**Origem legado:** `LoginSeguradoraController.cs` (BaseController) — 72 linhas

**Importância:** Permite login direto em seguradoras para corretores. Funcionalidade de nicho.

---

## 🟢 Fluxo 7 — Parametrização de Equipamentos (Parametrizacao)

**Views afetadas:** 5 diretórios (14 views no total)
- `Parametrizacao/` | `ParametrizacaoBeneficiario/`
- `ParametrizacaoCustomizacaoRelatorio/` | `ParametrizacaoRisco/` | `ParametrizacaoSeguradora/`

**Controller ausente:** 5 controllers diferentes no legado
**Origem legado:** `Parametrizacao*Controller.cs` (todos BaseController) — total ~400 linhas

**Importância:** Módulo multi-cálculo — parametrização de máquinas/equipamentos para cálculo de seguro agrícola. Baixa prioridade.

---

## 🟢 Fluxo 8 — Relatórios (Relatorio)

**Views afetadas:**
- `Relatorio/Index.cshtml` — página de relatórios (atualmente vazia)

**Controller ausente:** Nenhum
**Origem legado:** `RelatorioController.cs` — 33 linhas, retorna View vazia

---

## 🟢 Fluxo 9 — Teste de Permissões (TestePermissoes)

**Views afetadas:**
- `TestePermissoes/Index.cshtml`

**Controller ausente:** Nenhum
**Origem legado:** `TestePermissoesController.cs` — debug apenas

**Sugestão:** Remover views em produção

---

## Mapa de Impacto

```
Fluxo Perdido           | Impacto                 | Views | Complexidade | Services Existentes
------------------------|-------------------------|-------|--------------|-------------------
Cotação Multi-Cálculo   | 🔴 Funcionalidade core  |  7    | 🔴 Alta      | ICotacaoService ✅
Gestão de Usuários      | 🔴 Menu quebrado        |  6    | 🟢 Baixa     | IUsuarioService ✅ (mismatch)
UsuarioCanal            | 🟡 Hierarquia quebrada  |  3    | 🟡 Média     | IUsuarioService, IEstruturaNegocioService ✅
UsuarioPontoAtendimento | 🟡 Hierarquia quebrada  |  3    | 🟡 Média     | IUsuarioService, IEstruturaNegocioService ✅
Configuration           | 🟡 Config ausente       |  2    | 🟢 Baixa     | IInfraServices ✅
LoginSeguradora         | 🟢 Funcionalidade nicho |  1    | 🟢 Baixa     | ❌
Parametrização          | 🟢 Multi-cálculo        | 14    | 🔴 Alta      | ❌ (sem services)
Relatório               | 🟢 Placeholder          |  1    | 🟢 Baixa     | ❌
TestePermissões         | 🟢 Debug                |  1    | 🟢 Baixa     | ❌
```

---

## Ação Imediata Recomendada

1. **Corrigir view discovery dos 4 Page controllers com sufixo "Page"** (🟢 Baixa complexidade)
   - `ProdutosPageController` → caminho explícito para `Views/Produtos/`
   - `PropostasPageController` → caminho explícito para `Views/Propostas/`
   - `ApolicesPageController` → caminho explícito para `Views/Apolices/`
   - `UsuarioPageController` → caminho explícito para `Views/Usuario/`
   - Remover `CotacaoAgricolaPageController` (duplicata)

2. **Recriar controllers de Gestão de Usuário** (🟡 Média complexidade)
   - `UsuarioController` (renomear de `UsuarioPageController`)
   - `UsuarioCanalController`
   - `UsuarioPontoAtendimentoController`

3. **Recriar ConfigurationController** (🟢 Baixa — services existem)
