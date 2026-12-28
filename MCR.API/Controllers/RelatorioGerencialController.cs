using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MCR.API.Services.Interfaces;

namespace MCR.API.Controllers;

[Authorize(Roles = "Administrador, Gestor do Canal")]
public class RelatorioGerencialController : Controller
{
    private readonly IRelatorioGerencialService _service;

    public RelatorioGerencialController(IRelatorioGerencialService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? ano, int? trimestre)
    {
        var anoRef = ano.HasValue && ano.Value >= 2000 && ano.Value <= 2100 ? ano.Value : DateTime.Now.Year;
        var trimRef = trimestre.HasValue && trimestre.Value >= 1 && trimestre.Value <= 4
            ? trimestre.Value
            : ((DateTime.Now.Month - 1) / 3) + 1;

        var model = await _service.ObterAsync(anoRef, trimRef);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarFaturamento(int ano, int trimestre, string? valorFaturado, string? observacao)
    {
        var (sucesso, mensagem) = await _service.RegistrarFaturamentoAsync(ano, trimestre, valorFaturado, observacao, GetUserId());
        TempData["Sucesso"] = sucesso;
        TempData["Mensagem"] = mensagem;
        return RedirectToAction(nameof(Index), new { ano, trimestre });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CorrigirPremio(Guid aceiteStatusId, string? novoPremioTotal, string? justificativa, int ano, int trimestre)
    {
        var (sucesso, mensagem) = await _service.CorrigirPremioAceiteAsync(aceiteStatusId, novoPremioTotal, justificativa, GetUserId());
        TempData["Sucesso"] = sucesso;
        TempData["Mensagem"] = mensagem;
        return RedirectToAction(nameof(Index), new { ano, trimestre });
    }

    private Guid? GetUserId()
    {
        var value = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
