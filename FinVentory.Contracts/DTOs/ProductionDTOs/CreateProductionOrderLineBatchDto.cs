namespace FinVentoryAPI.DTOs.ProductionDTOs
{
    public class CreateProductionOrderLineBatchDto
    {
        public int ItemBatchId { get; set; }
        public decimal Qty { get; set; }                   // planned consumption from this batch
    }
}
