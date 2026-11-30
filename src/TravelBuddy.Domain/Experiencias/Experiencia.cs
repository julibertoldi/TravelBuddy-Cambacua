using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace TravelBuddy.Experiencias;

public class Experiencia : CreationAuditedAggregateRoot<Guid>
{
    public Guid DestinoId { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public string Contenido { get; private set; } = string.Empty;
    public ExperienciaValoracion Valoracion { get; private set; }
    public string PalabrasClave { get; private set; } = string.Empty;

    protected Experiencia()
    {
    }

    public Experiencia(
        Guid id,
        Guid destinoId,
        Guid usuarioId,
        string titulo,
        string contenido,
        ExperienciaValoracion valoracion,
        string? palabrasClave)
        : base(id)
    {
        DestinoId = destinoId;
        UsuarioId = usuarioId;
        SetTitulo(titulo);
        SetContenido(contenido);
        SetValoracion(valoracion);
        SetPalabrasClave(palabrasClave);
    }

    public void SetDestinoId(Guid destinoId) => DestinoId = destinoId;

    public void SetTitulo(string titulo) =>
        Titulo = Check.NotNullOrWhiteSpace(titulo, nameof(titulo), maxLength: 200);

    public void SetContenido(string contenido) =>
        Contenido = Check.NotNullOrWhiteSpace(contenido, nameof(contenido), maxLength: 2000);

    public void SetValoracion(ExperienciaValoracion valoracion)
    {
        if (!Enum.IsDefined(valoracion))
        {
            throw new BusinessException("TravelBuddy:Experiencia:ValoracionInvalida");
        }

        Valoracion = valoracion;
    }

    public void SetPalabrasClave(string? palabrasClave)
    {
        var value = palabrasClave ?? string.Empty;
        Check.Length(value, nameof(palabrasClave), maxLength: 200);
        PalabrasClave = value;
    }
}
