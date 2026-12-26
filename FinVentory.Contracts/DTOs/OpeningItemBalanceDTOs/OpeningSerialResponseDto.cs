namespace FinVentoryAPI.DTOs.OpeningItemBalanceDTOs
{
    public class OpeningSerialResponseDto
    {
        public int SerialId { get; set; }
        public string SerialNo { get; set; } = string.Empty;
        public int Status { get; set; } 
        public DateTime? WarrantyExpiry { get; set; }
    }
}
