# Resumo Visual das Mudanças - Permissões e Visualização de Propostas

## 🔄 Fluxo de Permissões - ANTES vs DEPOIS

### ANTES (main-antes-alteracoes)

```
┌─────────────────────────────────────────────────────────┐
│  Usuário acessa lista de propostas                      │
└───────────────────┬─────────────────────────────────────┘
                    │
                    ▼
        ┌───────────────────────┐
        │ É Administrador?     │
        └───────┬───────────────┘
                │ NÃO
                ▼
    ┌───────────────────────────────┐
    │ ObterUsuarioPermissoes()      │
    │ - Consulta UsuarioEstrutura   │
    │   Negocio APENAS              │
    └───────┬───────────────────────┘
            │
            ▼
    ┌───────────────────────────────┐
    │ Aplicar Filtros (AND)         │
    │ - CorretoraId E               │
    │ - CanalId E                   │
    │ - PontoAtendimentoId          │
    └───────┬───────────────────────┘
            │
            ▼
    ┌───────────────────────────────┐
    │ Filtrar por Perfil            │
    │ - Corretor: bloqueia alguns   │
    │   status                      │
    └───────┬───────────────────────┘
            │
            ▼
    ┌───────────────────────────────┐
    │ Retornar Propostas            │
    └───────────────────────────────┘
```

### DEPOIS (main atual)

```
┌─────────────────────────────────────────────────────────┐
│  Usuário acessa lista de propostas                      │
└───────────────────┬─────────────────────────────────────┘
                    │
                    ▼
        ┌───────────────────────┐
        │ É Administrador?     │
        └───────┬───────────────┘
                │ SIM ──────────────┐
                │                    │
                │ NÃO                │
                ▼                    │
    ┌───────────────────────────────┐│
    │ ObterUsuarioPermissoes()      ││
    │ - Consulta UsuarioEstrutura   ││
    │   Negocio                     ││
    │                               ││
    │ Se Consultor:                 ││
    │ - Consulta UsuarioPontoAtend  ││
    │   imento (NOVO!)              ││
    │   - Como UsuarioId OU         ││
    │   - Como LideradoId            ││
    └───────┬───────────────────────┘│
            │                         │
            ▼                         │
    ┌───────────────────────────────┐│
    │ Aplicar Filtros (OR) ⚠️       ││
    │ - CorretoraId OU              ││
    │ - CanalId OU                  ││
    │ - PontoAtendimentoId          ││
    │                               ││
    │ ⚠️ MUDANÇA CRÍTICA:           ││
    │ Agora usa OR ao invés de AND  ││
    └───────┬───────────────────────┘│
            │                         │
            ▼                         │
    ┌───────────────────────────────┐│
    │ Filtrar por Perfil            ││
    │ - Corretor: bloqueia menos    ││
    │   status                      ││
    │ - Consultor/Assistente: vê   ││
    │   todos status endosso/sinistro││
    └───────┬───────────────────────┘│
            │                         │
            ▼                         │
    ┌───────────────────────────────┐│
    │ Retornar Propostas            ││
    └───────────────────────────────┘│
                                     │
                                     │
                    ┌────────────────┘
                    │
                    ▼
        ┌───────────────────────────┐
        │ Admin vê TODAS propostas  │
        │ (ignora estrutura)         │
        └───────────────────────────┘
```

---

## 📊 Comparação de Lógica de Filtros

### ANTES: Filtros Sequenciais (AND implícito)

```
Proposta precisa atender TODOS os critérios:
┌─────────────────────────────────────────┐
│ Se tem CorretoraId → filtra            │
│ Se tem CanalId → filtra                 │
│ Se tem PontoAtendimentoId → filtra     │
│                                         │
│ Resultado: Interseção (AND)            │
└─────────────────────────────────────────┘

❌ PROBLEMA: 
   - Proposta com CanalId=A mas PontoAtendimentoId=NULL
   - Usuário tem permissão em Canal A
   - Proposta NÃO aparece (porque PontoAtendimentoId é NULL)
```

### DEPOIS: Filtros com OR

```
Proposta precisa atender QUALQUER critério:
┌─────────────────────────────────────────┐
│ (CorretoraId match) OU                  │
│ (CanalId match) OU                      │
│ (PontoAtendimentoId match)              │
│                                         │
│ Resultado: União (OR)                   │
└─────────────────────────────────────────┘

✅ SOLUÇÃO:
   - Proposta com CanalId=A mas PontoAtendimentoId=NULL
   - Usuário tem permissão em Canal A
   - Proposta APARECE (porque CanalId match)
```

---

## 🔍 Consulta de Permissões - Consultor

### ANTES

```csharp
// Apenas UsuarioEstruturaNegocio
var userEn = _context.UsuarioEstruturaNegocio
    .Where(x => x.UsuarioId == userId)
    .ToList();
```

### DEPOIS

```csharp
// 1. UsuarioEstruturaNegocio (como antes)
var userEn = _context.UsuarioEstruturaNegocio
    .Where(x => x.UsuarioId == userId)
    .ToList();

// 2. UsuarioPontoAtendimento (NOVO!)
if (IsConsultor())
{
    var userPa = _context.UsuariosPontoAtendimento
        .Where(x => x.UsuarioId == userId || x.LideradoId == userId)
        .ToList();
    
    // União das permissões
    PontoAtendimentoIds = PontoAtendimentoIds.Union(paIds);
    CanalIds = CanalIds.Union(canalIds);
}
```

---

## 📋 Tabelas de Dados Envolvidas

### 1. UsuarioEstruturaNegocio
```
┌─────────────────────────────────────┐
│ UsuarioEstruturaNegocio             │
├─────────────────────────────────────┤
│ Id                                  │
│ UsuarioId                           │
│ CorretoraId (nullable)              │
│ CanalId (nullable)                  │
│ PontoAtendimentoId (nullable)       │
│ Ativo                               │
│ Excluido                            │
└─────────────────────────────────────┘
```

### 2. UsuarioPontoAtendimento ⚠️ NOVA CONSULTA
```
┌─────────────────────────────────────┐
│ UsuarioPontoAtendimento              │
├─────────────────────────────────────┤
│ Id                                  │
│ UsuarioId                           │
│ LideradoId ⚠️                       │
│ PontoAtendimentoId                  │
│ CanalId                             │
│ Ativo                               │
│ Excluido                            │
└─────────────────────────────────────┘

⚠️ Consultor pode estar como:
   - UsuarioId (consultor direto)
   - LideradoId (consultor liderado)
```

### 3. Propostas
```
┌─────────────────────────────────────┐
│ Propostas                            │
├─────────────────────────────────────┤
│ Id                                  │
│ CodigoProposta                      │
│ Status                              │
│ CorretoraId (nullable)              │
│ CanalId (nullable)                  │
│ PontoAtendimentoId (nullable)       │
│ Ativo                               │
│ Excluido                            │
└─────────────────────────────────────┘
```

---

## 🎯 Cenários de Teste

### Cenário 1: Consultor com UsuarioEstruturaNegocio apenas
```
✅ ANTES: Funcionava
❓ DEPOIS: Funciona se tiver dados em UsuarioPontoAtendimento também?
```

### Cenário 2: Consultor com UsuarioPontoAtendimento apenas
```
❌ ANTES: Não funcionava
✅ DEPOIS: Funciona (NOVA funcionalidade)
```

### Cenário 3: Consultor com ambas as tabelas
```
✅ ANTES: Funcionava
✅ DEPOIS: Funciona (união das permissões)
```

### Cenário 4: Consultor como LideradoId
```
❌ ANTES: Não funcionava
✅ DEPOIS: Funciona (NOVA funcionalidade)
```

### Cenário 5: Proposta com CanalId mas PontoAtendimentoId NULL
```
❌ ANTES: Não aparecia (filtro AND)
✅ DEPOIS: Aparece (filtro OR)
```

### Cenário 6: Admin
```
✅ ANTES: Via propostas baseado em estrutura
✅ DEPOIS: Vê TODAS as propostas (ignora estrutura)
```

---

## 🔧 Checklist de Diagnóstico

### Para identificar o problema:

1. **Verificar UsuarioPontoAtendimento:**
   - [ ] Consultor tem registros?
   - [ ] Registros estão como UsuarioId ou LideradoId?
   - [ ] PontoAtendimentoId e CanalId estão corretos?

2. **Verificar UsuarioEstruturaNegocio:**
   - [ ] Consultor tem registros?
   - [ ] PontoAtendimentoId e CanalId estão preenchidos?

3. **Verificar Propostas:**
   - [ ] Propostas têm PontoAtendimentoId/CanalId preenchidos?
   - [ ] Há propostas com campos NULL?

4. **Comparar ambientes:**
   - [ ] Exportar dados de UsuarioPontoAtendimento do ambiente local
   - [ ] Comparar com ambiente atual
   - [ ] Identificar diferenças

---

## 📝 Resumo das Mudanças Críticas

| # | Mudança | Impacto | Status |
|---|---------|---------|--------|
| 1 | Admin ignora estrutura | Alto | ✅ Implementado |
| 2 | Filtros AND → OR | **CRÍTICO** | ✅ Implementado |
| 3 | Consulta UsuarioPontoAtendimento | **CRÍTICO** | ✅ Implementado |
| 4 | Consultor como LideradoId | **CRÍTICO** | ✅ Implementado |
| 5 | Status bloqueados corretor | Baixo | ✅ Implementado |
| 6 | Novos status editáveis | Médio | ✅ Implementado |

---

## 🚨 Pontos de Atenção

1. **UsuarioPontoAtendimento é a chave!**
   - Esta tabela é consultada APENAS para consultores
   - Se não houver dados, consultor não verá propostas
   - Verificar se dados estão corretos no ambiente atual

2. **Lógica OR pode retornar mais propostas**
   - Verificar se isso é o comportamento esperado
   - Pode ser necessário ajustar permissões

3. **Admin agora vê tudo**
   - Verificar se isso é o comportamento esperado
   - Pode ser necessário ajustar se admin não deveria ver tudo

---

**Última atualização:** Análise realizada após remoção dos commits fe9bb58, 31b4135, 577ed94

