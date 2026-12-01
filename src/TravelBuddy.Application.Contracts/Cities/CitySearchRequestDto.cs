using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelBuddy.Cities
{
    public class CitySearchRequestDto
    //formato de datos que la API va a devolver al front
    {
        [StringLength(100)]
        public string? PartialName { get; set; }

        [StringLength(100)]
        public string? Pais { get; set; }
        public string? Region { get; set; }

        [Range(0, int.MaxValue)]
        public int? PoblacionMinima { get; set; }
    }
}
