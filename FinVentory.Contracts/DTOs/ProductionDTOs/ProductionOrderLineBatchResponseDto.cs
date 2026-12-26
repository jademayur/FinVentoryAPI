namespace FinVentoryAPI.DTOs.ProductionDTOs
{
    public class ProductionOrderLineBatchResponseDto
    {
        public int ProductionOrderLineBatchId { get; set; }
        public int ItemBatchId { get; set; }
        public string? BatchNo { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public decimal AvailableQty { get; set; }
        public decimal Qty { get; set; }                   // planned consumption from this batch
    }
}
