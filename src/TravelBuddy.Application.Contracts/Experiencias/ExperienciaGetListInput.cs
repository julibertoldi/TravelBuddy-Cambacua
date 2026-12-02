using System;
using Volo.Abp.Application.Dtos;

namespace TravelBuddy.Experiencias;

public class ExperienciaGetListInput : PagedAndSortedResultRequestDto
{
    public Guid? DestinoId { get; set; }
    public ExperienciaCategoria? Categoria { get; set; }
    public string? PalabrasClave { get; set; }
}
