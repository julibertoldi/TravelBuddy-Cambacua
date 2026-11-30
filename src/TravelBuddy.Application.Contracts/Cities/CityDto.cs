namespace TravelBuddy.Cities
{
    public class CityDto
    {
        public int Id { get; set; }
        public string? WikiDataId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public string? Region { get; set; }
        public int Population { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string? ImageUrl { get; set; }
    }
}