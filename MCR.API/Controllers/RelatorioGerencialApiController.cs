using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MCR.API.RelatorioGerencial.Domain.DTO;
using MCR.API.Services.Interfaces;

namespace MCR.API.Controllers;

[ApiController]
[Route("api/relatoriogerencial")]
[Authorize(Roles = "Administrador, Gestor do Canal")]
public class RelatorioGerencialApiController : ControllerBase
{
    private readonly IRelatorioGerencialService _service;

    public RelatorioGerencialApiController(IRelatorioGerencialService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Obter([FromQuery] int ano, [FromQuery] int trimestre)
    {
        try
        {
            var data = await _service.ObterAsync(ano, trimestre);
            return Ok(data);
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost("faturamento")]
    public async Task<IActionResult> RegistrarFaturamento([FromBody] FaturamentoRegistroDTO dto)
    {
        var (sucesso, mensagem) = await _service.RegistrarFaturamentoAsync(dto.Ano, dto.Trimestre, dto.ValorFaturado, dto.Observacao, GetUserId());
        if (!sucesso) return BadRequest(new { success = false, message = mensagem });
        return Ok(new { success = true, message = mensagem });
    }

    [HttpPost("correcoes")]
    public async Task<IActionResult> CorrigirPremio([FromBody] CorrigirPremioAceiteDTO dto)
    {
        var (sucesso, mensagem) = await _service.CorrigirPremioAceiteAsync(dto.AceiteStatusId, dto.NovoPremioTotal, dto.Justificativa, GetUserId());
        if (!sucesso) return BadRequest(new { success = false, message = mensagem });
        return Ok(new { success = true, message = mensagem });
    }

    private Guid? GetUserId()
    {
        var value = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
