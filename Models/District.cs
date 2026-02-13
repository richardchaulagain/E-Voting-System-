namespace E_Voting.Models
{
    public class District
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        // district number within province (we will assign sequentially)
        public int Number { get; set; }
        public int ProvinceId { get; set; }
        public Province? Province { get; set; }
    }
}
