using FinVentoryAPI.DTOs.PagedRequestDto;
using FinVentoryAPI.DTOs.PurchaseReturnDTOs;
using FinVentoryAPI.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FinVentoryAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PurchaseReturnController : ControllerBase
    {
        private readonly IPurchaseReturnService _service;

        public PurchaseReturnController(IPurchaseReturnService service)
        {
            _service = service;
        }

        // ────────────────────────────────────────────────────────────────────
        // POST  api/purchasereturn
        // ────────────────────────────────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreatePurchaseReturnMainDto dto)
        {
            try
            {
                var result = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById),
                    new { id = result.ReturnId }, result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ────────────────────────────────────────────────────────────────────
        // PUT  api/purchasereturn/{id}
        // ────────────────────────────────────────────────────────────────────
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdatePurchaseReturnMainDto dto)
        {
            try
            {
                var result = await _service.UpdateAsync(id, dto);
                if (!result) return NotFound(new { message = "Purchase return not found." });
                return Ok(new { message = "Purchase return updated successfully." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ────────────────────────────────────────────────────────────────────
        // DELETE  api/purchasereturn/{id}
        // ────────────────────────────────────────────────────────────────────
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var result = await _service.DeleteAsync(id);
                if (!result) return NotFound(new { message = "Purchase return not found." });
                return Ok(new { message = "Purchase return deleted successfully." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ────────────────────────────────────────────────────────────────────
        // GET  api/purchasereturn/{id}
        // ────────────────────────────────────────────────────────────────────
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                var result = await _service.GetByIdAsync(id);
                if (result == null) return NotFound(new { message = "Purchase return not found." });
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // ────────────────────────────────────────────────────────────────────
        // GET  api/purchasereturn
        // ────────────────────────────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var result = await _service.GetAllAsync();
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // ────────────────────────────────────────────────────────────────────
        // POST  api/purchasereturn/paged
        // ────────────────────────────────────────────────────────────────────
        [HttpPost("paged")]
        public async Task<IActionResult> GetPaged([FromBody] PagedRequestDto request)
        {
            try
            {
                var result = await _service.GetPagedAsync(request);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet("invoices-for-supplier/{supplierId}")]
        public async Task<IActionResult> GetInvoicesForSupplier(int supplierId)
        {
            try
            {
                var result = await _service.GetInvoicesForSupplierAsync(supplierId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("prefill-from-invoice")]
        public async Task<IActionResult> GetReturnPrefillFromInvoice([FromBody] List<int> invoiceIds)
        {
            try
            {
                var result = await _service.GetReturnPrefillFromInvoiceAsync(invoiceIds);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // PATCH api/purchasereturn/5/confirm  (submit for approval when enabled)
        [HttpPatch("{id:int}/confirm")]
        public async Task<IActionResult> Confirm(int id)
        {
            try
            {
                await _service.ConfirmAsync(id);
                return NoContent();
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
