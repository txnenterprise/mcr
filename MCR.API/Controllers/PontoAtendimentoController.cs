using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MCR.API.Models.ViewModels;
using MCR.API.Services.Interfaces;

namespace MCR.API.Controllers
{
    [Authorize]
    public class PontoAtendimentoController : Controller
    {
        private readonly IPontoAtendimentoService _service;
        private readonly ICanalService _canalService;
        private readonly IUsuarioEstruturaNegocioService _estruturaService;

        public PontoAtendimentoController(IPontoAtendimentoService service, ICanalService canalService, IUsuarioEstruturaNegocioService estruturaService)
        {
            _service = service;
            _canalService = canalService;
            _estruturaService = estruturaService;
        }

        private async Task CarregarCanais()
        {
            var canais = await _canalService.ObterTodosPaginadoAsync(null, null, 1, 999);

            // Corretor: só enxerga os canais que são dele
            var perfil = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
            if (perfil == "Corretor")
            {
                var (_, meusCanais, _) = await _estruturaService.ObterUsuarioPermissoes();
                if (meusCanais != null && meusCanais.Any())
                    canais = canais.Where(c => meusCanais.Contains(c.Id)).ToList();
            }

            ViewBag.Canais = new SelectList(canais.Select(c => new { c.Id, Text = c.RazaoSocial ?? c.NomeFantasia }), "Id", "Text");
        }

        [HttpGet]
        public async Task<IActionResult> Index(string pesquisaNome, string pesquisaAtivoInativo, int page = 1, int pageSize = 10)
        {
            var retorno = (await _service.ObterTodosPaginadoAsync(pesquisaNome, null, page, pageSize)).ToList();

            // Consultor: somente os PAs vinculados a ele
            var perfil = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
            if (perfil == "Consultor")
            {
                var (_, _, meusPAs) = await _estruturaService.ObterUsuarioPermissoes();
                var paIds = meusPAs ?? new List<Guid>();
                retorno = retorno.Where(p => paIds.Contains(p.Id)).ToList();
            }

            var model = new PontoAtendimentoModel
            {
                PesquisaNome = pesquisaNome,
                PesquisaAtivoInativo = pesquisaAtivoInativo,
                PaginaAtual = page,
                TotalPaginas = retorno.FirstOrDefault()?.TotalPages ?? 0,
                ListaPontosAtendimento = retorno
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Cadastrar()
        {
            await CarregarCanais();
            return View(new PontoAtendimentoModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cadastrar(PontoAtendimentoModel model)
        {
            // Corretor: não pode criar PA em canal que não é dele
            var perfil = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
            if (perfil == "Corretor")
            {
                var (_, meusCanais, _) = await _estruturaService.ObterUsuarioPermissoes();
                var canaisDoCorretor = meusCanais ?? new List<Guid>();
                if (model.PontoAtendimento == null || !canaisDoCorretor.Contains(model.PontoAtendimento.CanalId))
                {
                    model.PontoAtendimento ??= new MCR.API.Entities.PontoAtendimentoEntity();
                    model.PontoAtendimento.Mensagem = "Corretor só pode cadastrar ponto de atendimento nos canais que são seus.";
                    await CarregarCanais();
                    return View(model);
                }
            }

            model.PontoAtendimento.ImagemLogo = model.ObjectImagem ?? "";
            var cadastro = await _service.CadastrarAsync(model.PontoAtendimento);

            if (cadastro.Sucesso)
                return RedirectToAction(nameof(Index));

            model.PontoAtendimento.Mensagem = cadastro.Mensagem;
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Gerenciar(Guid id)
        {
            var pa = await _service.ObterPorIdAsync(id);
            if (pa == null)
                return RedirectToAction(nameof(Index));

            await CarregarCanais();
            return View(new PontoAtendimentoModel { PontoAtendimento = pa });
        }

        [HttpGet]
        public async Task<IActionResult> ListarPontosAtendimentoPorCanal(Guid canalId)
        {
            var pontos = await _service.ObterPorCanalAsync(canalId);
            var lista = pontos?.Select(p => new { id = p.Id.ToString(), text = p.RazaoSocial }).ToList() ?? new();
            return Json(lista);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Gerenciar(PontoAtendimentoModel model)
        {
            model.PontoAtendimento.ImagemLogo = model.ObjectImagem ?? "";
            var cadastro = await _service.AtualizarAsync(model.PontoAtendimento);

            if (cadastro.Sucesso)
                return RedirectToAction(nameof(Index));

            await CarregarCanais();
            model.PontoAtendimento.Mensagem = cadastro.Mensagem;
            return View(model);
        }
    }
}
