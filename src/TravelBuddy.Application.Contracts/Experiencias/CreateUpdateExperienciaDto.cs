using System;
using System.ComponentModel.DataAnnotations;

namespace TravelBuddy.Experiencias;

public class CreateUpdateExperienciaDto
{
    public Guid DestinoId { get; set; }

    [Required]
    [StringLength(200)]
    public string Titulo { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Contenido { get; set; } = string.Empty;

    public ExperienciaValoracion Valoracion { get; set; }

    [StringLength(200)]
    public string? PalabrasClave { get; set; }
}
