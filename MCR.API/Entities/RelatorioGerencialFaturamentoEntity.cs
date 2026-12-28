using System.ComponentModel.DataAnnotations;

namespace MCR.API.Entities;

public class RelatorioGerencialFaturamentoEntity
{
    [Key]
    public Guid Id { get; set; }
    public int Ano { get; set; }
    public int Trimestre { get; set; }
    public decimal ValorFaturado { get; set; }
    public string? Observacao { get; set; }
    public Guid? UsuarioId { get; set; }
    public DateTime DataRegistro { get; set; }
    public virtual UsuarioEntity? Usuario { get; set; }
}
