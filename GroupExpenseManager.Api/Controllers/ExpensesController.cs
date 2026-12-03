using GroupExpenseManager.Application.Expenses;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace GroupExpenseManager.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ExpensesController : ControllerBase
    {
        private readonly IExpenseAppService _expenseAppService;
        private readonly IWebHostEnvironment _environment;

        private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp"
        };

        public ExpensesController(IExpenseAppService expenseAppService, IWebHostEnvironment environment)
        {
            _expenseAppService = expenseAppService;
            _environment = environment;
        }

        [HttpPost("upload-image")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult> UploadImage([FromForm] IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "Vui lòng chọn tệp hình ảnh hợp lệ." });
            }

            if (file.Length > 10 * 1024 * 1024)
            {
                return BadRequest(new { message = "Kích thước ảnh tối đa là 10MB." });
            }

            var ext = Path.GetExtension(file.FileName);
            if (string.IsNullOrEmpty(ext) || !AllowedImageExtensions.Contains(ext))
            {
                return BadRequest(new { message = "Định dạng ảnh không được hỗ trợ." });
            }

            var webRoot = _environment.WebRootPath;
            if (string.IsNullOrWhiteSpace(webRoot))
            {
                webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            }

            var uploadsDir = Path.Combine(webRoot, "uploads", "expenses");
            Directory.CreateDirectory(uploadsDir);

            var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
            var filePath = Path.Combine(uploadsDir, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return Ok(new { imagePath = $"/uploads/expenses/{fileName}" });
        }

        [HttpPost]
        public async Task<ActionResult<Guid>> Create(CreateExpenseDto dto)
        {
            var id = await _expenseAppService.CreateExpenseAsync(dto);
            return Ok(id);
        }

        [HttpGet]
        public async Task<ActionResult<List<ExpenseDto>>> Get([FromQuery] Guid groupId, [FromQuery] DateTime? date)
        {
            var result = await _expenseAppService.GetExpensesAsync(groupId, date);
            return Ok(result);
        }

        [HttpGet("settlements")]
        public async Task<ActionResult<List<SettlementDto>>> GetSettlements([FromQuery] Guid groupId)
        {
            var result = await _expenseAppService.GetSettlementsAsync(groupId);
            return Ok(result);
        }

        [HttpPost("settle")]
        public async Task<ActionResult> SettleAll([FromQuery] Guid groupId)
        {
            await _expenseAppService.SettleAllExpensesAsync(groupId);
            return Ok();
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(Guid id)
        {
            await _expenseAppService.DeleteExpenseAsync(id);
            return NoContent();
        }
    }
}
