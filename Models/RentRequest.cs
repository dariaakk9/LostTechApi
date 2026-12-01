namespace LostTechApi.Models
{
    public class RentRequest
    {
        public string Renter { get; set; } = ""; // ФИО
        public int Days { get; set; } // Срок аренды

    }
}
