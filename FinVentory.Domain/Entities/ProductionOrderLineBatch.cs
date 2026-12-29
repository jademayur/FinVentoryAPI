namespace FinVentoryAPI.Entities
{
    public class ProductionOrderLineBatch
    {
        public int ProductionOrderLineBatchId { get; set; }

        public int ProductionOrderLineId { get; set; }
        public ProductionOrderLine ProductionOrderLine { get; set; } = null!;

        public int ItemBatchId { get; set; }
        public ItemBatch Batch { get; set; } = null!;

        public decimal Qty { get; set; }                   // planned consumption from this batch
    }
}
