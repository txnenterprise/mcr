# ORPHAN_VIEWS.md — Views Órfãs por Categoria

## ⚠️ Legenda
| Status | Significado |
|--------|------------|
| 🔴 ORFÃ | Nenhum controller corresponde |
| 🟡 MISMATCH | Controller existe mas view discovery falha |
| 🟢 OK | Controller corresponde |
| 🔵 DUPLICATA | Controller duplicado |

---

## 🔴 CATEGORIA 1 — Views sem Controller

### 1. Cotacao/ (7 views)
| Caminho | Controller Esperado | Status |
|---------|-------------------|--------|
| `Views/Cotacao/Index.cshtml` | `CotacaoController` | 🔴 ORFÃ |
| `Views/Cotacao/NovaCotacao.cshtml` | `CotacaoController` | 🔴 ORFÃ |
| `Views/Cotacao/EnviarCotacao.cshtml` | `CotacaoController` | 🔴 ORFÃ |
| `Views/Cotacao/Visualizar.cshtml` | `CotacaoController` | 🔴 ORFÃ |
| `Views/Cotacao/VisualizarCotacao.cshtml` | `CotacaoController` | 🔴 ORFÃ |
| `Views/Cotacao/RelatorioDemonstrativoCotacao.cshtml` | `CotacaoController` | 🔴 ORFÃ |
| `Views/Cotacao/DashboardGeral.cshtml` | `CotacaoController` | 🔴 ORFÃ |
| **Origem legado:** | `CotacaoController.cs` (BaseController) | Fluxo multi-cálculo completo |
| **Sugestão:** | Recriar controller a partir do legado ou remover views |

---

### 2. Usuario/ (6 views + 2 components)
| Caminho | Controller Esperado | Status |
|---------|-------------------|--------|
| `Views/Usuario/Index.cshtml` | `UsuarioController` | 🔴 ORFÃ |
| `Views/Usuario/Cadastrar.cshtml` | `UsuarioController` | 🔴 ORFÃ |
| `Views/Usuario/Editar.cshtml` | `UsuarioController` | 🔴 ORFÃ |
| `Views/Usuario/Bloquear.cshtml` | `UsuarioController` | 🔴 ORFÃ |
| `Views/Usuario/Desbloquear.cshtml` | `UsuarioController` | 🔴 ORFÃ |
| `Views/Usuario/ChangePassword.cshtml` | `UsuarioController` | 🔴 ORFÃ |
| `Views/Usuario/Components/UsuarioAlterar/` | `UsuarioController` | 🔴 ORFÃ |
| `Views/Usuario/Components/UsuarioCadastro/` | `UsuarioController` | 🔴 ORFÃ |
| **Problema:** | `UsuarioPageController` busca em `Views/UsuarioPage/` — não existe | |
| **Origem legado:** | `UsuarioController.cs` simples, sem BaseController | |
| **Sugestão:** | Renomear `UsuarioPageController` para `UsuarioController` OU criar symlink/cópia das views para `UsuarioPage/` | |

---

### 3. Configuration/ (2 views)
| Caminho | Controller Esperado | Status |
|---------|-------------------|--------|
| `Views/Configuration/EmailSetting.cshtml` | `ConfigurationController` | 🔴 ORFÃ |
| `Views/Configuration/MicrosoftAD.cshtml` | `ConfigurationController` | 🔴 ORFÃ |
| **Origem legado:** | `ConfigurationController.cs` — Email e Microsoft AD | |
| **Sugestão:** | Recriar controller se funcionalidade for necessária | |

---

### 4. LoginSeguradora/ (1 view)
| Caminho | Controller Esperado | Status |
|---------|-------------------|--------|
| `Views/LoginSeguradora/LoginSeguradora.cshtml` | `LoginSeguradoraController` | 🔴 ORFÃ |
| **Model:** | `@model MCR.API.Entities.LoginSeguradoraEntity` | |
| **Origem legado:** | `LoginSeguradoraController.cs` (BaseController) | |
| **Sugestão:** | Verificar se funcionalidade de login direto em seguradoras é necessária | |

---

### 5. Parametrizacao/ (2 views)
| Caminho | Controller Esperado | Status |
|---------|-------------------|--------|
| `Views/Parametrizacao/Index.cshtml` | `ParametrizacaoController` | 🔴 ORFÃ |
| `Views/Parametrizacao/Cadastrar.cshtml` | `ParametrizacaoController` | 🔴 ORFÃ |
| **Origem legado:** | `ParametrizacaoController.cs` (BaseController) | |
| **Sugestão:** | Módulo de parametrização de equipamentos — baixa prioridade | |

---

### 6. ParametrizacaoBeneficiario/ (3 views)
| Caminho | Controller Esperado | Status |
|---------|-------------------|--------|
| `Views/ParametrizacaoBeneficiario/*.cshtml` | `ParametrizacaoBeneficiarioController` | 🔴 ORFÃ |
| **Origem legado:** | `ParametrizacaoBeneficiarioController.cs` (BaseController) | |

### 7. ParametrizacaoCustomizacaoRelatorio/ (3 views)
| Caminho | Controller Esperado | Status |
|---------|-------------------|--------|
| `Views/ParametrizacaoCustomizacaoRelatorio/*.cshtml` | `ParametrizacaoCustomizacaoRelatorioController` | 🔴 ORFÃ |
| **Origem legado:** | `ParametrizacaoCustomizacaoRelatorioController.cs` (BaseController) | |

### 8. ParametrizacaoRisco/ (3 views)
| Caminho | Controller Esperado | Status |
|---------|-------------------|--------|
| `Views/ParametrizacaoRisco/*.cshtml` | `ParametrizacaoRiscoController` | 🔴 ORFÃ |
| **Origem legado:** | `ParametrizacaoRiscoController.cs` (BaseController) | |

### 9. ParametrizacaoSeguradora/ (3 views)
| Caminho | Controller Esperado | Status |
|---------|-------------------|--------|
| `Views/ParametrizacaoSeguradora/*.cshtml` | `ParametrizacaoSeguradoraController` | 🔴 ORFÃ |
| **Origem legado:** | `ParametrizacaoSeguradoraController.cs` (BaseController) | |

---

### 10. UsuarioCanal/ (3 views)
| Caminho | Controller Esperado | Status |
|---------|-------------------|--------|
| `Views/UsuarioCanal/Index.cshtml` | `UsuarioCanalController` | 🔴 ORFÃ |
| `Views/UsuarioCanal/Cadastrar.cshtml` | `UsuarioCanalController` | 🔴 ORFÃ |
| `Views/UsuarioCanal/Gerenciar.cshtml` | `UsuarioCanalController` | 🔴 ORFÃ |
| **Origem legado:** | `UsuarioCanalController.cs` (BaseController) | |
| **Sugestão:** | Necessário para gestão de canais por usuário | |

### 11. UsuarioPontoAtendimento/ (3 views)
| Caminho | Controller Esperado | Status |
|---------|-------------------|--------|
| `Views/UsuarioPontoAtendimento/Index.cshtml` | `UsuarioPontoAtendimentoController` | 🔴 ORFÃ |
| `Views/UsuarioPontoAtendimento/Cadastrar.cshtml` | `UsuarioPontoAtendimentoController` | 🔴 ORFÃ |
| `Views/UsuarioPontoAtendimento/Gerenciar.cshtml` | `UsuarioPontoAtendimentoController` | 🔴 ORFÃ |
| **Origem legado:** | `UsuarioPontoAtendimentoController.cs` (BaseController) | |
| **Sugestão:** | Necessário para gestão de PA por usuário | |

---

### 12. Relatorio/ (1 view)
| Caminho | Controller Esperado | Status |
|---------|-------------------|--------|
| `Views/Relatorio/Index.cshtml` | `RelatorioController` | 🔴 ORFÃ |
| **Origem legado:** | `RelatorioController.cs` | |
| **Sugestão:** | Página de relatórios — baixa prioridade | |

### 13. TestePermissoes/ (1 view)
| Caminho | Controller Esperado | Status |
|---------|-------------------|--------|
| `Views/TestePermissoes/Index.cshtml` | `TestePermissoesController` | 🔴 ORFÃ |
| **Origem legado:** | `TestePermissoesController.cs` | |
| **Sugestão:** | Debug/desenvolvimento — remover em produção | |

---

## 🟡 CATEGORIA 2 — View Discovery Mismatch (Page suffix)

| Views em | Controller | Busca em | Status |
|----------|-----------|----------|--------|
| `Views/Produtos/` | `ProdutosPageController` | `Views/ProdutosPage/` (não existe) | 🟡 MISMATCH |
| `Views/Propostas/` | `PropostasPageController` | `Views/PropostasPage/` (não existe) | 🟡 MISMATCH |
| `Views/Apolices/` | `ApolicesPageController` | `Views/ApolicesPage/` (não existe) | 🟡 MISMATCH |
| `Views/UsuarioPage/` | `UsuarioPageController` | `Views/UsuarioPage/` (não existe) | 🟡 MISMATCH |

**Correção necessária em TODOS:** Mover views para o diretório correto OU adicionar caminho explícito no `View()`.

---

## 🔵 CATEGORIA 3 — Controllers Duplicados

| Views em | Controller 1 | Controller 2 | Status |
|----------|-------------|-------------|--------|
| `Views/CotacaoAgricola/` | `CotacaoAgricolaController` ✅ | `CotacaoAgricolaPageController` ❌ | 🔵 DUPLICATA |

**Ação:** Remover `CotacaoAgricolaPageController` — `CotacaoAgricolaController` já serve as views corretamente.

---

## 📊 Resumo Numérico

| Categoria | Quantidade | Views Afetadas |
|-----------|-----------|----------------|
| 🔴 ORFÃ — Nenhum controller | **13 diretórios** | ~45 arquivos .cshtml |
| 🟡 MISMATCH — View discovery | **4 diretórios** | ~11 arquivos .cshtml |
| 🔵 DUPLICATA — Controller sobrando | **1 controller** | — |
| 🟢 OK — Controller corresponde | **22 diretórios** | Trabalhando |
