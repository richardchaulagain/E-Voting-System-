namespace E_Voting.Models
{
    public class Province
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        // numeric province id (1..7)
        public int Number { get; set; }
        public List<District> Districts { get; set; } = new();
    }
}
