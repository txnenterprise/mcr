# Análise das Coleções CBERS-4A no Catálogo STAC do INPE

> **Status:** Documento de referência técnica — validado em 28/07/2026
> **Validação:** Endpoints testados e respondendo corretamente (HTTP 200)
> **Relacionado:** [docs/monitoramento-lavoura.md](./monitoramento-lavoura.md) — Plano de implementação do módulo

## 1. Fonte de Dados

- **Catálogo:** INPE BDC STAC v1
- **Endpoint:** `https://data.inpe.br/bdc/stac/v1/`
- **Consulta principal:** `GET /collections`
- **Área de teste:** Sorriso-MT (bbox: -55.8,-12.6,-55.6,-12.4)

---

## 2. Coleções CBERS-4A Encontradas

Foram identificadas **12 coleções** relacionadas ao CBERS-4A. As 10 principais são:

| # | ID STAC | Sensor | Nível | Tipo |
|---|---------|--------|-------|------|
| 1 | `CB4A-MUX-L4-SR-1` | MUX | L4-SR | Surface Reflectance (COG) |
| 2 | `CB4A-MUX-L4-DN-1` | MUX | L4-DN | Digital Number (orto) |
| 3 | `CB4A-MUX-L2-DN-1` | MUX | L2-DN | Digital Number (sistem) |
| 4 | `CB4A-WFI-L4-SR-1` | WFI | L4-SR | Surface Reflectance (COG) |
| 5 | `CB4A-WFI-L4-DN-1` | WFI | L4-DN | Digital Number (orto) |
| 6 | `CB4A-WFI-L2-DN-1` | WFI | L2-DN | Digital Number (sistem) |
| 7 | `CB4A-WPM-L4-DN-1` | WPM | L4-DN | Digital Number (orto) |
| 8 | `CB4A-WPM-L2-DN-1` | WPM | L2-DN | Digital Number (sistem) |
| 9 | `CB4A-WPM-PCA-FUSED-1` | WPM | Fused | PCA Fusion 2m (COG) |
| 10 | `mosaic-cbers4a-paraiba-3m-1` | WFI | Mosaic | Mosaico Paraíba 3m |

+ 2 coleções Charter (`charter-wfi-1`, `charter-wpm-1`)

---

## 3. Características Técnicas por Sensor

### 3.1 MUX — Multispectral Camera

| Banda | Nome Comum | Faixa Espectral (μm) | Resolução Espacial | Uso |
|-------|-----------|----------------------|-------------------|-----|
| B5 | Blue | 0.45–0.52 | 16m | Análise geral |
| B6 | Green | 0.52–0.59 | 16m | Vegetação saudável |
| B7 | Red | 0.63–0.69 | 16m | **NDVI (denominador)** |
| B8 | NIR | 0.77–0.89 | 16m | **NDVI (numerador)** |
| CMASK | Quality | — | 16m | Máscara de nuvens |

- **Produto recomendado:** `CB4A-MUX-L4-SR-1` (Surface Reflectance, COG)
- **Formato:** Cloud Optimized GeoTIFF (COG)
- **Tipo de dado:** int16, escala 0.0001 (reflectância)
- **Nodata:** -9999
- **Tamanho por banda:** ~32–51 MB

### 3.2 WFI — Wide Field Imager

| Banda | Nome Comum | Faixa Espectral (μm) | Resolução Espacial | Uso |
|-------|-----------|----------------------|-------------------|-----|
| B13 | Blue | 0.45–0.52 | 55m | Análise geral |
| B14 | Green | 0.52–0.59 | 55m | Vegetação saudável |
| B15 | Red | 0.63–0.69 | 55m | **NDVI (denominador)** |
| B16 | NIR | 0.77–0.89 | 55m | **NDVI (numerador)** |
| CMASK | Quality | — | 55m | Máscara de nuvens |

- **Produto recomendado:** `CB4A-WFI-L4-SR-1` (Surface Reflectance, COG)
- **Formato:** Cloud Optimized GeoTIFF (COG)
- **Tipo de dado:** int16, escala 0.0001
- **Tamanho por banda:** ~230–354 MB
- **Cobertura:** ~8° por cena (imageira muito larga)

### 3.3 WPM — Wide Panchromatic Multispectral

| Banda | Nome Comum | Faixa Espectral (μm) | Resolução Espacial | Uso |
|-------|-----------|----------------------|-------------------|-----|
| B0 | Pan | 0.50–0.85 | **2m** | Pancromática |
| B1 | Blue | 0.45–0.52 | **8m** | Análise geral |
| B2 | Green | 0.52–0.59 | **8m** | Vegetação saudável |
| B3 | Red | 0.63–0.69 | **8m** | **NDVI (denominador)** |
| B4 | NIR | 0.77–0.89 | **8m** | **NDVI (numerador)** |

- **Produto DN:** `CB4A-WPM-L4-DN-1` — Digital Number (uint8, max 1024)
- **Produto Fusionado:** `CB4A-WPM-PCA-FUSED-1` — PCA RGB 2m (COG)
- **Formato DN:** GeoTIFF (NÃO é COG)
- **Formato Fusionado:** Cloud Optimized GeoTIFF (COG)
- **Tamanho por banda DN:** ~110–500 MB
- **Tamanho cena fusionada:** ~3.4–4.7 GB (!)

---

## 4. Avaliação para Agricultura

### 4.1 Qual coleção possui melhor resolução espacial?

**WPM** (`CB4A-WPM-L4-DN-1`) com **2m pancromática e 8m multiespectral**. É a melhor resolução disponível no CBERS-4A.

### 4.2 Qual coleção possui bandas suficientes para NDVI?

Todas as 3 câmeras possuem bandas Red e NIR necessárias para NDVI:

| Sensor | Banda Red | Banda NIR | Fórmula NDVI |
|--------|-----------|-----------|--------------|
| MUX | B7 (16m) | B8 (16m) | (B8-B7)/(B8+B7) |
| WFI | B15 (55m) | B16 (55m) | (B16-B15)/(B16+B15) |
| WPM | B3 (8m) | B4 (8m) | (B4-B3)/(B4+B3) |

**Produto fusionado WPM-PCA NÃO possui NIR** — apenas RGB. **Não serve para NDVI.**

### 4.3 Qual coleção é mais indicada para pequenas e médias propriedades?

**MUX L4-SR** (16m) ou **WPM L4-DN** (8m):

- **Propriedades > 50 ha:** MUX (16m) é suficiente
- **Propriedades < 50 ha:** WPM (8m) é necessário para detalhe adequado
- **WFI (55m):** Muito grosseiro para pequenas propriedades — cada pixel cobre ~0.3 ha

### 4.4 Qual coleção possui melhor custo-benefício?

**MUX L4-SR** (`CB4A-MUX-L4-SR-1`):

- ✅ Resolução adequada (16m) para a maioria das propriedades
- ✅ Surface Reflectance (não precisa de correção atmosférica)
- ✅ COG (acesso eficiente, download parcial)
- ✅ Tamanho aceitável (~32–51 MB por banda)
- ✅ Boa disponibilidade de cenas (12 para Sorriso-MT)
- ✅ CMASK incluso para filtragem de nuvens

### 4.5 Existe produto fusionado que combine pancromática e multiespectral?

**Sim:** `CB4A-WPM-PCA-FUSED-1`

- Combina B0 (pan 2m) + B1-B4 (multi 8m) via PCA (Principal Components Fusion)
- Resultado: imagem RGB a 2m
- **Limitação:** apenas canal RGB — **sem banda NIR**
- **Não serve para NDVI** — apenas visual

---

## 5. Teste Prático — Sorriso-MT

### 5.1 MUX L4-SR

| Item ID | Data | Cloud Cover | Status |
|---------|------|-------------|--------|
| CBERS_4A_MUX_20260630_217_129_L4 | 30/06/2026 | 0.005% | ✅ Disponível |
| CBERS_4A_MUX_20260630_217_128_L4 | 30/06/2026 | 0.004% | ✅ Disponível |
| CBERS_4A_MUX_20260625_218_128_L4 | 25/06/2026 | 16.3% | ✅ Disponível |

- **Total de cenas encontradas:** 12
- **Formato dos assets:** COG (`image/tiff; application=geotiff; profile=cloud-optimized`)
- **Acesso:** direto via URL HTTP (sem autenticação)

### 5.2 WFI L4-SR

- **Total de cenas encontradas:** 980
- **Cobertura:** imagens de ~8° (enormes)
- **Exemplo:** CBERS_4A_WFI_20260716_220_132_L4 — 11.3% cloud cover
- **Tamanho:** ~254–354 MB por banda

### 5.3 WPM L4-DN

- **Total de cenas encontradas:** 99
- **Exemplo:** CBERS_4A_WPM_20260630_217_129_L4
- **Cloud cover:** não informado no item
- **Tamanho:** B0 (pan) = 2.3 GB, B1-B4 = 110–168 MB cada

### 5.4 WPM PCA Fused

- **Total de cenas encontradas:** 34
- **Exemplo:** CBERS4A_WPM_PCA_RGB321_20260429_217_128
- **Cloud cover:** null (não informado)
- **Tamanho:** 3.4–4.7 GB por cena (!)

---

## 6. Análise dos Assets

| Coleção | Formato | COG | Bandas | NIR | Tamanho típico |
|---------|---------|-----|--------|-----|----------------|
| MUX L4-SR | COG | ✅ | 4 + CMASK | ✅ B8 | 32–51 MB/banda |
| WFI L4-SR | COG | ✅ | 4 + CMASK | ✅ B16 | 230–354 MB/banda |
| WPM L4-DN | GeoTIFF | ❌ | 4 + Pan | ✅ B4 | 110–500 MB/banda |
| WPM PCA Fused | COG | ✅ | RGB | ❌ | 3.4–4.7 GB/cena |

**Todos os assets são GeoTIFF.** Acesso direto via URL pública, sem necessidade de autenticação.

---

## 7. Comparativo Final

| Coleção | Sensor | Resolução | Bandas | NDVI | COG | SR | Recomendação |
|---------|--------|-----------|--------|------|-----|-----|-------------|
| CB4A-MUX-L4-SR-1 | MUX | 16m | 4+CMASK | ✅ | ✅ | ✅ | **PRINCIPAL** — melhor custo-benefício |
| CB4A-WFI-L4-SR-1 | WFI | 55m | 4+CMASK | ✅ | ✅ | ✅ | Complementar — monitoramento regional |
| CB4A-WPM-L4-DN-1 | WPM | 8m | 4+Pan | ✅ | ❌ | ❌ | Alta resolução — propriedades pequenas |
| CB4A-WPM-PCA-FUSED-1 | WPM | 2m | RGB | ❌ | ✅ | ❌ | Visual apenas — sem NIR |

---

## 8. Recomendação para MVP

### Coleção principal: `CB4A-MUX-L4-SR-1`

**Justificativa técnica:**

1. **Surface Reflectance:** valores já corrigidos atmosfericamente — pronto para NDVI
2. **COG:** acesso eficiente, permite download de apenas a área de interesse (via windowing)
3. **16m:** resolução adequada para propriedades > 20 ha (cada pixel = 0.0256 ha)
4. **Bandas:** Red (B7, 660nm) + NIR (B8, 830nm) — fórmula NDVI padrão
5. **CMASK:** máscara de nuvens inclusa — facilita filtragem
6. **Disponibilidade:** 12 cenas para Sorriso-MT em Jun/Jul 2026
7. **Acesso:** URL pública, sem autenticação
8. **Tamanho:** ~32–51 MB por banda — viável para download temporário

### Coleção complementar: `CB4A-WPM-L4-DN-1`

Para propriedades < 20 ha, usar WPM (8m) com conversão DN → Reflectância.

### Fórmula NDVI (MUX L4-SR)

```
NDVI = (B8 - B7) / (B8 + B7)
```

Onde B7 e B8 são valores de reflectância (escala 0.0001).

### Fluxo de Integração (futuro)

```
1. STAC Search: /search?collections=CB4A-MUX-L4-SR-1&bbox={bbox}&datetime={date}
2. Filtrar: cloud_cover < 20%
3. Selecionar: cena mais recente
4. Download: bands B7 + B8 via URL (COG windowing)
5. Recorte: polígono da propriedade (rasterio/geopandas)
6. Processamento: NDVI = (NIR - Red) / (NIR + Red)
7. Persistência: estatísticas + JSON
8. Cleanup: remover arquivos temporários
```

### Autenticação

**Não necessária.** O catálogo STAC do INPE é público. Todos os assets são acessíveis via URLs HTTP diretas.

---

## 9. Endpoints Oficiais

| Recurso | URL |
|---------|-----|
| Catálogo STAC | `https://data.inpe.br/bdc/stac/v1/` |
| Coleções | `https://data.inpe.br/bdc/stac/v1/collections` |
| Busca STAC | `https://data.inpe.br/bdc/stac/v1/search` |
| Dados (assets) | `https://data.inpe.br/bdc/data/` |

**⚠️ Não utilizar endpoints legados** (`dpi.inpe.br/cbers4a-stac`, `dpi.inpe.br/cbers-stac`) — podem estar descontinuados.

---

## 10. Validação dos Endpoints

| Endpoint | Status | Data Validação |
|----------|--------|----------------|
| `https://data.inpe.br/bdc/stac/v1/` | ✅ 200 OK | 28/07/2026 |
| `https://data.inpe.br/bdc/stac/v1/collections` | ✅ 200 OK | 28/07/2026 |
| `https://data.inpe.br/bdc/stac/v1/collections/CB4A-MUX-L4-SR-1` | ✅ 200 OK | 28/07/2026 |
| `https://data.inpe.br/bdc/stac/v1/collections/CB4A-WFI-L4-SR-1` | ✅ 200 OK | 28/07/2026 |
| `https://data.inpe.br/bdc/stac/v1/collections/CB4A-WPM-L4-DN-1` | ✅ 200 OK | 28/07/2026 |
| `https://data.inpe.br/bdc/stac/v1/search?collections=CB4A-MUX-L4-SR-1&bbox=...` | ✅ 200 OK | 28/07/2026 |
| `https://data.inpe.br/bdc/stac/v1/search?collections=CB4A-WFI-L4-SR-1&bbox=...` | ✅ 200 OK | 28/07/2026 |
| `https://data.inpe.br/bdc/stac/v1/search?collections=CB4A-WPM-PCA-FUSED-1&bbox=...` | ✅ 200 OK | 28/07/2026 |

### Conformidade STAC

O catálogo implementa:
- `https://api.stacspec.org/v1.0.0/core`
- `https://api.stacspec.org/v1.0.0/collections`
- `https://api.stacspec.org/v1.0.0/item-search`
- `https://api.stacspec.org/v1.0.0/item-search#sort`
- `https://api.stacspec.org/v1.0.0/item-search#fields`
- `https://api.stacspec.org/v1.0.0/item-search#query`
- `https://api.stacspec.org/v1.0.0/item-search#filter`
- `https://api.stacspec.org/v1.0.0/ogcapi-features/`

---

## 11. Documentos Relacionados

| Documento | Caminho | Relação |
|-----------|---------|---------|
| Monitoramento da Lavoura (MVP) | `docs/monitoramento-lavoura.md` | Plano de implementação — usa esta análise como base |
| Architecture Map | `ARCHITECTURE_MAP.md` | Arquitetura do sistema MCR |
| Project Context | `PROJECT_CONTEXT.md` | Contexto geral do projeto |
