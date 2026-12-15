# Google Maps DrawingManager — Contexto e Plano de Correção

## Situação Atual

O `DrawingManager` do Google Maps JavaScript API foi **descontinuado em agosto/2025** e **removido em v3.65** (maio/2026). O VPS-mcr usa `drawing` library para desenhar polígonos de talhões no mapa.

## Fix Temporário Aplicado

Pinado `&v=3.64` (quarterly channel) em todos os 5 arquivos:

| Arquivo | Status |
|---|---------|
| `Views/Talhao/Cadastrar.cshtml` | ✅ `v=3.64` |
| `Views/Talhao/Gerenciar.cshtml` | ✅ `v=3.64` |
| `Views/Propriedade/Gerenciar.cshtml` | ✅ `v=3.64` |
| `Views/Cliente/Gerenciar.cshtml` | ✅ `v=3.64` |
| `Views/Cliente/Cadastrar.cshtml` | ✅ `v=3.64` |

**Janela de viabilidade:** até **agosto/2026** quando o quarterly pular para v3.65.

## O que Fazer em Agosto/2026

### Opção A: Baixar JS local (rápido)
1. Acessar `https://maps.googleapis.com/maps/api/js?key=SUA_KEY&libraries=places,drawing,geometry&v=3.64`
2. Salvar como `/wwwroot/lib/google-maps/v3.64/maps.js`
3. Trocar script tags de CDN para local: `src="~/lib/google-maps/v3.64/maps.js?key=..."`
4. **Atenção:** Google pode ter restrições de uso offline no ToS

### Opção B: Wrapper Custom de Polygon Drawing (recomendada)
Criar mousedown/click handler no `google.maps.Map` nativo que reimplementa o fluxo do DrawingManager:
- Clique esquerdo = adicionar vértice
- Duplo-clique = fechar polígono
- Usar `google.maps.Polygon({ editable: true })` para edição posterior
- ~30 linhas de código
- Independente de versão da API

### Opção C: Migrar para Leaflet (já testada, rejeitada)
- O usuário rejeitou porque "nem de longe fica perto do Google"
- Mantido backup em `Cadastrar.cshtml.bak` caso precise revisitar

## Arquivos Afetados

### Views com Google Maps API:
- `Views/Talhao/Cadastrar.cshtml` — DrawingManager (polígono) + DirectionsService + Geocoder
- `Views/Talhao/Gerenciar.cshtml` — Mapa para visualização/edição
- `Views/Propriedade/Gerenciar.cshtml` — Mapa para visualização
- `Views/Cliente/Gerenciar.cshtml` — Mapa para visualização
- `Views/Cliente/Cadastrar.cshtml` — Mapa para cadastro

### APIs Google usadas:
- `google.maps.Map` — mapa base
- `google.maps.drawing.DrawingManager` — desenho de polígonos (**REMOVIDO**)
- `google.maps.Geocoder` — geocoding/reverse geocoding
- `google.maps.DirectionsService` — rotas de acesso
- `google.maps.geometry.spherical.computeArea` — cálculo de área
- `google.maps.Marker` — marcadores
- `google.maps.Polygon` — polígonos

### API Key:
- Chave: `AIzaSyBjUtP8FEbSpKjbU4JY6p9LU-vURNN7e48`
- Config: `appsettings.json` → `GoogleMaps:ApiKey` (hardcoded como fallback)
- Restrição: verificar Google Cloud Console → HTTP Referrers

## Backup
- `Views/Talhao/Cadastrar.cshtml.bak` — versão original com Google Maps v3.55
