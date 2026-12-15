using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MCR.API.Services.Interfaces;

namespace MCR.API.Controllers
{
    [Authorize(Roles = "Administrador, Corretor")]
    public class CulturaController : Controller
    {
        private readonly ICulturaService _service;

        public CulturaController(ICulturaService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string pesquisaNome, string pesquisaAtivoInativo, int page = 1, int pageSize = 10)
        {
            bool? ativo = pesquisaAtivoInativo switch
            {
                "Sim" => true,
                "Não" => false,
                _ => null
            };

            var retorno = (await _service.ObterTodosPaginadoAsync(pesquisaNome, null, null, ativo, page, pageSize)).ToList();

            ViewBag.PesquisaNome = pesquisaNome;
            ViewBag.PesquisaAtivoInativo = pesquisaAtivoInativo;
            ViewBag.PaginaAtual = page;

            return View(retorno);
        }

        [HttpGet("Cultura/Cadastrar")]
        public IActionResult Cadastrar()
        {
            return View(new Models.CulturaModel
            {
                Cultura = new MCR.API.Entities.CulturaEntity()
            });
        }

        [HttpPost("Cultura/Cadastrar")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cadastrar(Models.CulturaModel model)
        {
            var nomeExistente = (await _service.ObterTodosPaginadoAsync()).Any(c => c.Nome == model.Cultura.Nome && c.Ativo);
            if (nomeExistente)
            {
                model.Cultura.Sucesso = false;
                model.Cultura.Mensagem = "Já existe uma cultura com essa descrição.";
                return View(model);
            }

            var cadastro = await _service.CadastrarAsync(model.Cultura);

            if (cadastro.Sucesso)
                return RedirectToAction(nameof(Index));

            model.Cultura.Mensagem = cadastro.Mensagem;
            return View(model);
        }

        [HttpGet("Cultura/Editar/{id}")]
        public async Task<IActionResult> Editar(Guid id)
        {
            var cultura = await _service.ObterPorIdAsync(id);
            var model = new Models.CulturaModel { Cultura = cultura };
            model.Grupos = await _service.ObterGruposPorCulturaAsync(id);
            return View(model);
        }

        [HttpPost("Cultura/Editar")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(Models.CulturaModel model)
        {
            var cadastro = await _service.AtualizarAsync(model.Cultura);

            if (cadastro.Sucesso)
                return RedirectToAction(nameof(Editar), new { id = model.Cultura.Id });

            model.Cultura.Mensagem = cadastro.Mensagem;
            model.Grupos = await _service.ObterGruposPorCulturaAsync(model.Cultura.Id);
            return View(model);
        }

        // ===== Grupos de Maturação =====

        [HttpPost("Cultura/SalvarGrupo")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SalvarGrupo(Guid culturaId, Guid? id, string nome)
        {
            var result = await _service.SalvarGrupoAsync(culturaId, id, nome);
            TempData["CulturaMsg"] = result.Id != Guid.Empty
                ? "Grupo salvo com sucesso."
                : "Não foi possível salvar o grupo (verifique nome duplicado ou vazio).";
            return RedirectToAction(nameof(Editar), new { id = culturaId });
        }

        [HttpPost("Cultura/ExcluirGrupo")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExcluirGrupo(Guid id, Guid culturaId)
        {
            await _service.ExcluirGrupoAsync(id);
            TempData["CulturaMsg"] = "Grupo (e suas variedades) excluído.";
            return RedirectToAction(nameof(Editar), new { id = culturaId });
        }

        // ===== Variedades =====

        [HttpPost("Cultura/SalvarVariedade")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SalvarVariedade(Guid grupoId, Guid? id, string nome, Guid culturaId)
        {
            var result = await _service.SalvarVariedadeAsync(grupoId, id, nome);
            TempData["CulturaMsg"] = result.Id != Guid.Empty
                ? "Variedade salva com sucesso."
                : "Não foi possível salvar a variedade (verifique nome duplicado ou vazio).";
            return RedirectToAction(nameof(Editar), new { id = culturaId });
        }

        [HttpPost("Cultura/ExcluirVariedade")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExcluirVariedade(Guid id, Guid culturaId)
        {
            await _service.ExcluirVariedadeAsync(id);
            TempData["CulturaMsg"] = "Variedade excluída.";
            return RedirectToAction(nameof(Editar), new { id = culturaId });
        }

        [HttpPost("Cultura/Inativar/{id}")]
        public async Task<IActionResult> Inativar(Guid id)
        {
            await _service.InativarAsync(id);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Cultura/Ativar/{id}")]
        public async Task<IActionResult> Ativar(Guid id)
        {
            await _service.AtivarAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}
