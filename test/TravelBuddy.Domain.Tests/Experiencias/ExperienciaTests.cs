using System;
using Shouldly;
using TravelBuddy.Experiencias;
using Volo.Abp;
using Xunit;

namespace TravelBuddy.Experiencias.Tests;

public class ExperienciaTests
{
    [Fact]
    public void Constructor_accepts_valid_values_and_optional_keywords()
    {
        var experience = Create();

        experience.Titulo.ShouldBe("Mi viaje");
        experience.Contenido.ShouldBe("Una gran experiencia");
        experience.Valoracion.ShouldBe(ExperienciaValoracion.Buena);
        experience.PalabrasClave.ShouldBe(string.Empty);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Title_is_required(string title)
    {
        Should.Throw<ArgumentException>(() => Create(title: title));
    }

    [Fact]
    public void Title_cannot_exceed_200_characters()
    {
        Should.Throw<ArgumentException>(() => Create(title: new string('t', 201)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Content_is_required(string content)
    {
        Should.Throw<ArgumentException>(() => Create(content: content));
    }

    [Fact]
    public void Content_cannot_exceed_2000_characters()
    {
        Should.Throw<ArgumentException>(() => Create(content: new string('c', 2001)));
    }

    [Fact]
    public void Keywords_cannot_exceed_200_characters()
    {
        var experience = Create();

        Should.Throw<ArgumentException>(() => experience.SetPalabrasClave(new string('k', 201)));
    }

    [Fact]
    public void Rating_must_be_a_defined_value()
    {
        var experience = Create();

        var exception = Should.Throw<BusinessException>(
            () => experience.SetValoracion((ExperienciaValoracion)5));

        exception.Code.ShouldBe("TravelBuddy:Experiencia:ValoracionInvalida");
    }

    private static Experiencia Create(
        string title = "Mi viaje",
        string content = "Una gran experiencia",
        string? keywords = null)
    {
        return new Experiencia(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            title,
            content,
            ExperienciaValoracion.Buena,
            keywords);
    }
}
