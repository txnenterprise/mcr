using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MCR.API.Services.Interfaces;

namespace MCR.API.Controllers
{
    [Authorize]
    public class PropostasDocumentosController : Controller
    {
        private readonly IPropostasDocumentosService _service;
        private readonly IPropostasService _propostasService;

        public PropostasDocumentosController(IPropostasDocumentosService service, IPropostasService propostasService)
        {
            _service = service;
            _propostasService = propostasService;
        }

        /// <summary>
        /// Upload do arquivo (apenas processa o arquivo e retorna base64).
        /// A gravação do documento acontece no SalvarDocumento, com o PropostaId real do formulário.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> UploadFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return Json(new { success = false, message = "Nenhum arquivo enviado." });

            try
            {
                using var ms = new MemoryStream();
                await file.CopyToAsync(ms);
                var base64 = Convert.ToBase64String(ms.ToArray());
                return Json(new
                {
                    success = true,
                    message = "Arquivo carregado com sucesso",
                    data = base64,
                    path = file.FileName,
                    nome = file.FileName,
                    extensao = Path.GetExtension(file.FileName)
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// Grava o documento no formulário (base64 + tipo + propostaId vindos do form).
        /// </summary>
        [HttpPost("SalvarDocumento")]
        [RequestSizeLimit(52428800)]
        public async Task<IActionResult> SalvarDocumento(Guid propostaId, string tipoDocumento, string arquivoBase64, string arquivoNome)
        {
            try
            {
                if (propostaId == Guid.Empty)
                    return Json(new { success = false, message = "Proposta não informada." });
                if (string.IsNullOrWhiteSpace(arquivoBase64))
                    return Json(new { success = false, message = "Selecione um arquivo antes de enviar." });

                var usuarioIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                var usuarioId = Guid.TryParse(usuarioIdStr, out var uid) ? uid : Guid.Empty;

                var documento = await _service.CadastrarDocumentoAsync(propostaId, tipoDocumento, arquivoBase64, arquivoNome, usuarioId);
                if (documento == null)
                    return Json(new { success = false, message = "Proposta não encontrada ou dados inválidos." });

                return Json(new { success = true, message = "Documento salvo com sucesso!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Erro ao salvar documento: " + ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Listar(Guid propostaId)
        {
            try
            {
                var docs = await _service.ListarPorPropostaAsync(propostaId);
                return Json(new { success = true, data = docs });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Excluir(Guid id)
        {
            try
            {
                var result = await _service.ExcluirDocumentoAsync(id);
                return Json(new { success = result, message = result ? "Documento excluído!" : "Erro ao excluir." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Download(Guid id)
        {
            try
            {
                var (conteudo, nome, contentType) = await _service.DownloadDocumentoAsync(id);
                if (conteudo == null)
                    return Json(new { success = false, message = "Documento não encontrado." });

                return File(conteudo, contentType, nome);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<string?> ObterStatusProposta(Guid propostaId)
        {
            var proposta = await _propostasService.ObterPorIdAsync(propostaId);
            return proposta?.Status;
        }
    }
}
