using MCR.API.RelatorioGerencial.Domain.DTO;

namespace MCR.API.Services.Interfaces;

public interface IRelatorioGerencialService
{
    Task<RelatorioGerencialResponse> ObterAsync(int ano, int trimestre);
    Task<(bool Sucesso, string Mensagem)> RegistrarFaturamentoAsync(int ano, int trimestre, string? valorFaturado, string? observacao, Guid? usuarioId);
    Task<(bool Sucesso, string Mensagem)> CorrigirPremioAceiteAsync(Guid aceiteStatusId, string? novoPremioTotal, string? justificativa, Guid? usuarioId);
}
