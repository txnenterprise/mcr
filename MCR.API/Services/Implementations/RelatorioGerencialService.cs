using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MCR.API.Entities;
using MCR.API.Helpers;
using MCR.API.RelatorioGerencial.Domain.DTO;
using MCR.API.Repository;
using MCR.API.Services.Interfaces;

namespace MCR.API.Services.Implementations;

public class RelatorioGerencialService : IRelatorioGerencialService
{
    private readonly DbContextMCR _context;

    public RelatorioGerencialService(DbContextMCR context)
    {
        _context = context;
    }

    private static DateTime ParaBrasilia(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddHours(-3);

    public async Task<RelatorioGerencialResponse> ObterAsync(int ano, int trimestre)
    {
        if (ano <= 0) ano = DateTime.UtcNow.Year;
        if (trimestre < 1 || trimestre > 4) trimestre = ((DateTime.UtcNow.Month - 1) / 3) + 1;

        var anoIni = new DateTime(ano, 1, 1);
        var trimIni = anoIni.AddMonths((trimestre - 1) * 3);
        var trimFim = anoIni.AddMonths(trimestre * 3);

        var aceites = await _context.PropostaStatusAceita
            .AsNoTracking()
            .Include(x => x.Usuario)
            .Include(x => x.Proposta).ThenInclude(p => p.PontoAtendimento)
            .Include(x => x.Proposta).ThenInclude(p => p.Cultura)
            .Include(x => x.Proposta).ThenInclude(p => p.Safra)
            .Include(x => x.Proposta).ThenInclude(p => p.PropostasProdutos).ThenInclude(pp => pp.Seguradora)
            .ToListAsync();

        var ids = aceites.Select(a => a.PropostaId).Distinct().ToList();
        var calcDict = new Dictionary<Guid, decimal>();
        if (ids.Any())
        {
            calcDict = await _context.PropostasProdutos
                .AsNoTracking()
                .Where(pp => ids.Contains(pp.PropostaId))
                .GroupBy(pp => pp.PropostaId)
                .Select(g => new { Key = g.Key, Total = g.Sum(x => x.PremioTotal) })
                .ToDictionaryAsync(g => g.Key, g => g.Total);
        }

        decimal? PremioBase(PropostaStatusAceitaEntity a, out bool semValor)
        {
            if (a.PremioTotalSnapshot.HasValue)
            {
                semValor = false;
                return a.PremioTotalSnapshot.Value;
            }
            if (calcDict.TryGetValue(a.PropostaId, out var total))
            {
                semValor = false;
                return total;
            }
            semValor = true;
            return null;
        }

        var unicos = aceites
            .GroupBy(a => a.PropostaId)
            .Select(g => g.OrderBy(a => a.DataStatus).First())
            .Select(a => (Aceite: a, DataAceiteLocal: ParaBrasilia(a.DataStatus)))
            .ToList();

        var ateTrimestre = unicos
            .Where(x => x.DataAceiteLocal >= anoIni && x.DataAceiteLocal < trimFim)
            .ToList();
        var doTrimestre = ateTrimestre
            .Where(x => x.DataAceiteLocal >= trimIni)
            .OrderBy(x => x.DataAceiteLocal)
            .ToList();

        decimal baseAcumulada = 0m;
        foreach (var x in ateTrimestre)
        {
            var b = PremioBase(x.Aceite, out _);
            if (b.HasValue) baseAcumulada += b.Value;
        }

        var itens = new List<RelatorioGerencialItemDTO>();
        decimal baseTrimestre = 0m;
        var qtdSemValor = 0;
        foreach (var x in doTrimestre)
        {
            var a = x.Aceite;
            var premioBase = PremioBase(a, out var semValor);
            if (semValor) qtdSemValor++;
            if (premioBase.HasValue) baseTrimestre += premioBase.Value;

            var p = a.Proposta;
            itens.Add(new RelatorioGerencialItemDTO
            {
                PropostaId = a.PropostaId,
                AceiteStatusId = a.Id,
                NumeroProposta = string.IsNullOrWhiteSpace(a.NumeroProposta) ? a.PropostaId.ToString() : a.NumeroProposta,
                PontoAtendimento = p?.PontoAtendimento?.NomeFantasia,
                UsuarioAceite = a.Usuario?.Name,
                Seguradora = p?.PropostasProdutos?.OrderBy(pp => pp.Opcao).FirstOrDefault()?.Seguradora?.NomeFantasia,
                Cultura = p?.Cultura?.Nome,
                Safra = p?.Safra == null ? null : $"{p.Safra.Descricao} {p.Safra.AnoReferencia}",
                PremioTotalAceite = premioBase ?? 0m,
                OrigemBase = a.PremioTotalSnapshot.HasValue
                    ? (a.PremioSnapshotOrigem ?? PremioSnapshotOrigem.Digitado)
                    : (semValor ? "SEM_VALOR" : "CALCULO_SEM_SNAPSHOT"),
                PremioSnapshot = a.PremioTotalSnapshot,
                SubFederalSnapshot = a.SubFederalSnapshot,
                SubEstadualSnapshot = a.SubEstadualSnapshot,
                SemValor = semValor,
                DataCotacao = p?.DataCotacao,
                StatusAtual = p?.Status,
                DataAceite = x.DataAceiteLocal
            });
        }

        var faturamentosRaw = await _context.RelatorioGerencialFaturamentos
            .AsNoTracking()
            .Include(f => f.Usuario)
            .Where(f => f.Ano == ano)
            .OrderBy(f => f.Trimestre)
            .ThenBy(f => f.DataRegistro)
            .ToListAsync();

        var jaFaturadoAnterior = faturamentosRaw
            .Where(f => f.Trimestre < trimestre)
            .Sum(f => f.ValorFaturado);

        var franquiaProporcional = 5000000m * (trimestre * 3) / 12m;
        var excedente = Math.Max(baseAcumulada - franquiaProporcional, 0m);
        var remuneracaoAcumulada = excedente * 0.003m;

        return new RelatorioGerencialResponse
        {
            Ano = ano,
            Trimestre = trimestre,
            Itens = itens,
            Totais = new RelatorioGerencialTotaisDTO
            {
                Ano = ano,
                Trimestre = trimestre,
                QtdAceitesTrimestre = itens.Count,
                QtdSemValor = qtdSemValor,
                BaseTrimestre = baseTrimestre,
                BaseAcumuladaAno = baseAcumulada,
                FranquiaProporcional = franquiaProporcional,
                ExcedenteAcumulado = excedente,
                RemuneracaoAcumulada = remuneracaoAcumulada,
                JaFaturadoAnterior = jaFaturadoAnterior,
                RemuneracaoTrimestre = remuneracaoAcumulada - jaFaturadoAnterior
            },
            Faturamentos = faturamentosRaw.Select(f => new RelatorioGerencialFaturamentoDTO
            {
                Id = f.Id,
                Ano = f.Ano,
                Trimestre = f.Trimestre,
                ValorFaturado = f.ValorFaturado,
                Observacao = f.Observacao,
                Usuario = f.Usuario?.Name,
                DataRegistro = f.DataRegistro
            }).ToList()
        };
    }

    public async Task<(bool Sucesso, string Mensagem)> RegistrarFaturamentoAsync(int ano, int trimestre, string? valorFaturado, string? observacao, Guid? usuarioId)
    {
        if (ano < 2000 || ano > 2100 || trimestre < 1 || trimestre > 4)
            return (false, "Ano ou trimestre inválido para o faturamento.");

        var valor = PremioTotalParser.Parse(valorFaturado);
        if (valor == null || valor.Value <= 0)
            return (false, "Valor faturado é obrigatório e deve ser maior que zero.");

        _context.RelatorioGerencialFaturamentos.Add(new RelatorioGerencialFaturamentoEntity
        {
            Id = Guid.NewGuid(),
            Ano = ano,
            Trimestre = trimestre,
            ValorFaturado = valor.Value,
            Observacao = string.IsNullOrWhiteSpace(observacao) ? null : observacao.Trim(),
            UsuarioId = usuarioId,
            DataRegistro = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();
        return (true, "Faturamento registrado com sucesso.");
    }

    public async Task<(bool Sucesso, string Mensagem)> CorrigirPremioAceiteAsync(Guid aceiteStatusId, string? novoPremioTotal, string? justificativa, Guid? usuarioId)
    {
        if (string.IsNullOrWhiteSpace(justificativa))
            return (false, "Justificativa é obrigatória para corrigir o prêmio do aceite.");

        var novoValor = PremioTotalParser.Parse(novoPremioTotal);
        if (novoValor == null || novoValor.Value <= 0)
            return (false, "Novo prêmio é obrigatório e deve ser um valor válido maior que zero.");

        var aceite = await _context.PropostaStatusAceita
            .AsTracking()
            .FirstOrDefaultAsync(x => x.Id == aceiteStatusId);
        if (aceite == null)
            return (false, "Aceite não encontrado.");

        var competencia = ParaBrasilia(aceite.DataStatus);
        var anoComp = competencia.Year;
        var trimComp = ((competencia.Month - 1) / 3) + 1;

        var trimestreFaturado = await _context.RelatorioGerencialFaturamentos
            .AnyAsync(f => f.Ano == anoComp && f.Trimestre == trimComp);
        if (trimestreFaturado)
            return (false, "O trimestre da competência deste aceite já foi faturado; o prêmio não pode mais ser corrigido.");

        _context.PropostaAceiteCorrecoes.Add(new PropostaAceiteCorrecaoEntity
        {
            Id = Guid.NewGuid(),
            AceiteStatusId = aceite.Id,
            PropostaId = aceite.PropostaId,
            ValorAnterior = aceite.PremioTotalSnapshot,
            ValorNovo = novoValor.Value,
            Justificativa = justificativa.Trim(),
            UsuarioId = usuarioId,
            DataCorrecao = DateTime.UtcNow
        });

        aceite.PremioTotalSnapshot = novoValor.Value;
        aceite.PremioSnapshotOrigem = PremioSnapshotOrigem.Corrigido;
        aceite.PremioTotal = novoValor.Value.ToString("C2", new CultureInfo("pt-BR"));

        await _context.SaveChangesAsync();
        return (true, "Prêmio do aceite corrigido com sucesso.");
    }
}
