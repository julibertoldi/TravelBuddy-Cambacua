using System;
using Volo.Abp.Application.Dtos;

namespace TravelBuddy.Experiencias;

public class ExperienciaDto : CreationAuditedEntityDto<Guid>
{
    public Guid DestinoId { get; set; }
    public Guid UsuarioId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Contenido { get; set; } = string.Empty;
    public ExperienciaValoracion Valoracion { get; set; }
    public string PalabrasClave { get; set; } = string.Empty;
    public string AutorNombre { get; set; } = string.Empty;
    public string? AutorFotoUrl { get; set; }
}
