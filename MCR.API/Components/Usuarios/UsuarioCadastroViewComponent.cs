using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MCR.API.Entities;
using MCR.API.Services.Interfaces;

namespace MCR.API.Components.Usuarios
{
    public class UsuarioCadastroViewComponent : BaseViewComponent
    {
        private readonly ICorretoraService _corretoraService;
        private readonly ICanalService _canalService;
        private readonly IPontoAtendimentoService _pontoAtendimentoService;
        private readonly IUsuarioService _usuarioService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UsuarioCadastroViewComponent(
            ICorretoraService corretoraService,
            ICanalService canalService,
            IPontoAtendimentoService pontoAtendimentoService,
            IUsuarioService usuarioService,
            IHttpContextAccessor httpContextAccessor)
        {
            _corretoraService = corretoraService;
            _canalService = canalService;
            _pontoAtendimentoService = pontoAtendimentoService;
            _usuarioService = usuarioService;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var model = new UsuarioCadastroDTO();

            // Perfis criáveis pelo usuário logado (mesma regra do UsuarioPageController.ObterPerfisCriaveis)
            var perfilLogado = _httpContextAccessor.HttpContext?.User?
                .FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "";
            var perfisCriaveis = perfilLogado switch
            {
                "Administrador" => new List<string> { "Administrador", "Corretor", "Gestor do Canal", "Consultor", "Assistente" },
                "Corretor" => new List<string> { "Gestor do Canal", "Consultor", "Assistente" },
                "Gestor do Canal" => new List<string> { "Consultor", "Assistente" },
                "Consultor" => new List<string> { "Assistente" },
                _ => new List<string>()
            };

            ViewData["ListaPerfis"] = perfisCriaveis
                .Select(p => new SelectListItem { Text = p, Value = p })
                .ToList();

            // Consultores visíveis pelo logado (para o vínculo do assistente)
            var consultores = (await _usuarioService.ObterTodosPaginadoAsync(null, null, 1, 200))
                .Where(u => u.Success && u.Role == "Consultor")
                .Select(u => new { u.Id, Text = u.Name ?? u.UserName })
                .OrderBy(u => u.Text)
                .ToList();
            ViewBag.Consultores = new SelectList(consultores, "Id", "Text");

            // Logado é consultor? → pré-seleciona ele próprio como vínculo padrão do assistente
            var perfilLogado2 = _httpContextAccessor.HttpContext?.User?
                .FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "";
            var meuIdStr = _httpContextAccessor.HttpContext?.User?
                .FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            ViewBag.VinculoConsultorDefault = (perfilLogado2 == "Consultor" && Guid.TryParse(meuIdStr, out var meuIdC))
                ? meuIdC
                : (Guid?)null;

            var corretoraLista = (await _corretoraService.ObterTodosAsync()).ToList();
            if (corretoraLista.Count == 1)
                model.DefaultCorretoraId = corretoraLista.First().Id;

            ViewBag.Corretora = new SelectList(corretoraLista.Select(x => new { id = x.Id, text = x.NomeFantasia }).OrderBy(x => x.text).ToList(), "id", "text");

            // Limites do plano por corretora para validação no botão "Adicionar" (máx. PA)
            var limitePorCorretora = corretoraLista
                .Where(c => c.Plano != null)
                .GroupBy(c => c.Id)
                .ToDictionary(
                    g => g.Key.ToString(),
                    g => new
                    {
                        plano = g.First().Plano!.Nome,
                        maxUsuarios = g.First().Plano.MaximoUsuarios,
                        maxPa = g.First().Plano.MaximoPAsPorUsuario
                    });
            ViewBag.LimitePorCorretora = System.Text.Json.JsonSerializer.Serialize(limitePorCorretora);

            var canaisLista = new List<CanalEntity>();
            if (model.DefaultCorretoraId.HasValue)
            {
                canaisLista = (await _canalService.ObterPorCorretoraAsync(model.DefaultCorretoraId.Value)).ToList();
                if (canaisLista.Count == 1)
                    model.DefaultCanalId = canaisLista.First().Id;
            }
            ViewBag.Canal = new SelectList(canaisLista.Select(x => new { id = x.Id, text = x.RazaoSocial ?? x.NomeFantasia }).OrderBy(x => x.text).ToList(), "id", "text");

            var pontosAtendimentoLista = new List<PontoAtendimentoEntity>();
            if (model.DefaultCanalId.HasValue)
            {
                pontosAtendimentoLista = (await _pontoAtendimentoService.ObterPorCanalAsync(model.DefaultCanalId.Value)).ToList();
                if (pontosAtendimentoLista.Count == 1)
                    model.DefaultPontoAtendimentoId = pontosAtendimentoLista.First().Id;
            }
            ViewBag.PontoAtendimento = new SelectList(pontosAtendimentoLista.Select(x => new { id = x.Id, text = x.RazaoSocial }).OrderBy(x => x.text).ToList(), "id", "text");

            ViewBag.CorretoraCount = corretoraLista.Count;
            ViewBag.CanalCount = canaisLista.Count;
            ViewBag.PACount = pontosAtendimentoLista.Count;

            Console.WriteLine($"[DEBUG UsuarioCadastro] Corretoras: {corretoraLista.Count}, Canais: {canaisLista.Count}, PAs: {pontosAtendimentoLista.Count}");
            if (corretoraLista.Count > 0)
                Console.WriteLine($"[DEBUG UsuarioCadastro] Primeira corretora: {corretoraLista.First().Id} - {corretoraLista.First().NomeFantasia}");
            if (canaisLista.Count > 0)
                Console.WriteLine($"[DEBUG UsuarioCadastro] Primeiro canal: {canaisLista.First().Id} - {canaisLista.First().RazaoSocial}");

            return View(model);
        }
    }
}
