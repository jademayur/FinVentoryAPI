using FinVentoryAPI.DTOs.PagedRequestDto;
using FinVentoryAPI.DTOs.SalesInvoiceDTOs;

namespace FinVentoryAPI.Services.Interfaces
{
    public interface ISalesInvoiceService
    {
    
        Task<SalesInvoiceResponseDto> CreateAsync(CreateSalesInvoiceMainDto dto);
        Task<List<SalesInvoiceResponseDto>> GetAllAsync();
        Task<SalesInvoiceResponseDto?> GetByIdAsync(int id);
        Task<bool> UpdateAsync(int id, UpdateSalesInvoiceMainDto dto);
        Task<bool> DeleteAsync(int id); 
        Task<PagedResponseDto<SalesInvoiceResponseDto>> GetPagedAsync(PagedRequestDto request);
        Task<List<SalesInvoiceListDto>>      GetByCustomerAsync(int businessPartnerId);
        Task<SalesInvoiceResponseDto?>       GetForReturnAsync(int invoiceId);

        Task<InvoicePrefillDto> GetInvoicePrefillFromDeliveryAsync(List<int> deliveryIds);
        
        Task<bool> ConfirmAsync(int id);
        Task<bool> CancelAsync(int id);
        Task PostConfirmSideEffectsAsync(int invoiceId);
                
    }
}
