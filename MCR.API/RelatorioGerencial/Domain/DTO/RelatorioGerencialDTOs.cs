namespace MCR.API.RelatorioGerencial.Domain.DTO;

public class RelatorioGerencialItemDTO
{
    public Guid PropostaId { get; set; }
    public Guid AceiteStatusId { get; set; }
    public string NumeroProposta { get; set; } = string.Empty;
    public string? PontoAtendimento { get; set; }
    public string? UsuarioAceite { get; set; }
    public string? Seguradora { get; set; }
    public string? Cultura { get; set; }
    public string? Safra { get; set; }
    public decimal PremioTotalAceite { get; set; }
    public string OrigemBase { get; set; } = string.Empty;
    public decimal? PremioSnapshot { get; set; }
    public decimal? SubFederalSnapshot { get; set; }
    public decimal? SubEstadualSnapshot { get; set; }
    public bool SemValor { get; set; }
    public DateTime? DataCotacao { get; set; }
    public string? StatusAtual { get; set; }
    public DateTime DataAceite { get; set; }
}

public class RelatorioGerencialTotaisDTO
{
    public int Ano { get; set; }
    public int Trimestre { get; set; }
    public int QtdAceitesTrimestre { get; set; }
    public int QtdSemValor { get; set; }
    public decimal BaseTrimestre { get; set; }
    public decimal BaseAcumuladaAno { get; set; }
    public decimal FranquiaProporcional { get; set; }
    public decimal ExcedenteAcumulado { get; set; }
    public decimal RemuneracaoAcumulada { get; set; }
    public decimal JaFaturadoAnterior { get; set; }
    public decimal RemuneracaoTrimestre { get; set; }
}

public class RelatorioGerencialFaturamentoDTO
{
    public Guid Id { get; set; }
    public int Ano { get; set; }
    public int Trimestre { get; set; }
    public decimal ValorFaturado { get; set; }
    public string? Observacao { get; set; }
    public string? Usuario { get; set; }
    public DateTime DataRegistro { get; set; }
}

public class RelatorioGerencialResponse
{
    public int Ano { get; set; }
    public int Trimestre { get; set; }
    public List<RelatorioGerencialItemDTO> Itens { get; set; } = new();
    public RelatorioGerencialTotaisDTO Totais { get; set; } = new();
    public List<RelatorioGerencialFaturamentoDTO> Faturamentos { get; set; } = new();
}

public class FaturamentoRegistroDTO
{
    public int Ano { get; set; }
    public int Trimestre { get; set; }
    public string? ValorFaturado { get; set; }
    public string? Observacao { get; set; }
}

public class CorrigirPremioAceiteDTO
{
    public Guid AceiteStatusId { get; set; }
    public string? NovoPremioTotal { get; set; }
    public string? Justificativa { get; set; }
}
