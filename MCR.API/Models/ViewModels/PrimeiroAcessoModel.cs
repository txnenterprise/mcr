using System.ComponentModel.DataAnnotations;

namespace MCR.API.Models.ViewModels
{
    public class PrimeiroAcessoModel
    {
        public string? Email { get; set; }

        [Required(ErrorMessage = "Informe a senha atual.")]
        [DataType(DataType.Password)]
        public string SenhaAtual { get; set; }

        [Required(ErrorMessage = "Informe a nova senha.")]
        [DataType(DataType.Password)]
        public string NovaSenha { get; set; }

        [Required(ErrorMessage = "Confirme a nova senha.")]
        [DataType(DataType.Password)]
        public string ConfirmarNovaSenha { get; set; }
    }
}
