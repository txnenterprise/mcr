using System.ComponentModel.DataAnnotations;

namespace MCR.API.Entities;

public class PropostaAceiteCorrecaoEntity
{
    [Key]
    public Guid Id { get; set; }
    public Guid AceiteStatusId { get; set; }
    public Guid PropostaId { get; set; }
    public decimal? ValorAnterior { get; set; }
    public decimal ValorNovo { get; set; }
    public string Justificativa { get; set; } = string.Empty;
    public Guid? UsuarioId { get; set; }
    public DateTime DataCorrecao { get; set; }
    public virtual UsuarioEntity? Usuario { get; set; }
}
